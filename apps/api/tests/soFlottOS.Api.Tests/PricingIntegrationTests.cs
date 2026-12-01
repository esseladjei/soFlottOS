using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Data.Repositories;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Domain.Entities.Pricing;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Dtos.Pricing;
using soFlottOS.Api.Services;
using soFlottOS.Api.Services.Email;
using soFlottOS.Api.Services.Pricing;
using Xunit;

namespace soFlottOS.Api.Tests;

/// <summary>
/// End-to-end booking through the engine: service-coded invoice numbers, tax treatment per client
/// country, the legacy fallback when no profile exists and the persisted calculation snapshot.
/// </summary>
public sealed class PricingIntegrationTests
{
    private static readonly PricingOptions Tariff = new() { BaseFee = 19.50m, RatePerKilometer = 1.35m, VatRate = 0.19m, MinimumCharge = 25m };

    private static (OrderService Orders, IPricingCalculationService Engine) Build(EmailTestDatabase database)
    {
        var context = database.Context;
        var clients = new ClientRepository(context);
        var emails = new EmailCommunications(EmailSamples.Queue(context));
        var engine = PricingEngineFactory.Create(context, Tariff);
        var invoices = new InvoiceService(new EmailTestInvoiceRepository(context), clients, EmailSamples.Seller(), emails);
        var availability = new BookingAvailabilityService(context, TimeProvider.System, new MessageLocale(new HttpContextAccessor { HttpContext = new DefaultHttpContext() }));
        var orders = new OrderService(new OrderRepository(context), clients, new UserRepository(context), new FakeRoutingService(), new FakeGeocodingService(),
            new PricingService(Tariff), engine, invoices, new FakeNotificationQueue(), emails, new BusinessTransaction(context), availability);
        return (orders, engine);
    }

    private static Client Client(string country, string? vatId = "IE1234567X")
    {
        var client = EmailSamples.Order().Client;
        client.Country = country;
        client.TaxIdNumber = vatId;
        return client;
    }

    private static CreateOrderRequest Booking(int clientId) => new()
    {
        ClientId = clientId, PickupAddress = "Pickup", DropoffAddress = "Dropoff",
        PickupContactName = "Anna", PickupPhone = "+49111", DropoffContactName = "Max", DropoffPhone = "+49222",
    };

    private static readonly CurrentUser Admin = new(1, UserRole.Admin, "admin@example.com");

    [Fact]
    public async Task ClientSaves_RejectUnknownCountryBeforePersistenceOrNotifications()
    {
        using var database = new EmailTestDatabase();
        var repository = new ClientRepository(database.Context);
        var emails = new FakeEmailCommunications();
        var service = new ClientService(repository, emails);
        var request = new SaveClientRequest { Country = "Deutchland" };

        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(request));
        Assert.Empty(await database.Context.Clients.ToListAsync());
        Assert.Empty(emails.OnboardedClients);

        database.Context.Clients.Add(Client("Germany"));
        await database.Context.SaveChangesAsync();
        var caller = new CurrentUser(3, UserRole.Client, "owner@example.com");
        await Assert.ThrowsAsync<ValidationException>(() => service.UpdateAsync(
            7, request with { TaxTreatmentOverride = TaxTreatment.NonTaxableThirdCountry }, caller));
        Assert.Equal("Germany", (await database.Context.Clients.SingleAsync()).Country);
    }

    [Fact]
    public async Task ClientSaves_AllowUnknownCountryWithAdminTaxOverride()
    {
        using var database = new EmailTestDatabase();
        var repository = new ClientRepository(database.Context);
        var service = new ClientService(repository, new FakeEmailCommunications());
        var request = new SaveClientRequest
        {
            Country = "Deutchland",
            TaxTreatmentOverride = TaxTreatment.NonTaxableThirdCountry,
        };

        var created = await service.CreateAsync(request);
        var updated = await service.UpdateAsync(
            created.Id,
            request with { Country = "Unrecognised country", TaxTreatmentOverride = TaxTreatment.ReverseChargeEu },
            Admin);

        Assert.Equal("Deutchland", created.Country);
        Assert.Equal(TaxTreatment.NonTaxableThirdCountry, created.EffectiveTaxTreatment);
        Assert.Equal("Unrecognised country", updated.Country);
        Assert.Equal(TaxTreatment.ReverseChargeEu, updated.EffectiveTaxTreatment);
    }

    [Fact]
    public async Task ClientSaves_AllowUnrelatedEditWhenExistingTaxOverrideCoversUnknownCountry()
    {
        using var database = new EmailTestDatabase();
        var client = Client("Deutchland");
        client.TaxTreatmentOverride = TaxTreatment.NonTaxableThirdCountry;
        database.Context.Clients.Add(client);
        await database.Context.SaveChangesAsync();
        var service = new ClientService(new ClientRepository(database.Context), new FakeEmailCommunications());
        var request = new SaveClientRequest
        {
            CompanyName = "Updated company",
            Country = "Deutchland",
        };
        var caller = new CurrentUser(3, UserRole.Client, "owner@example.com");

        var updated = await service.UpdateAsync(client.Id, request, caller);

        Assert.Equal("Updated company", updated.CompanyName);
        Assert.Equal("Deutchland", updated.Country);
        Assert.Equal(TaxTreatment.NonTaxableThirdCountry, updated.EffectiveTaxTreatment);
        Assert.Equal(TaxTreatment.NonTaxableThirdCountry, updated.TaxTreatmentOverride);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task UnknownCountry_BlocksQuotesAndBookings_WithOrWithoutEngineProfile(bool withProfile)
    {
        using var database = new EmailTestDatabase();
        database.Context.Clients.Add(Client("Deutchland"));
        if (withProfile)
        {
            database.Context.PricingProfiles.Add(new PricingProfile
            {
                Name = "Delivery", BusinessUnit = BusinessUnit.Express, ServiceType = ServiceType.OnDemandDelivery,
                Strategy = PricingStrategyType.FixedPrice, FixedPrice = 100m, IsDefault = true,
            });
        }
        await database.Context.SaveChangesAsync();
        var (orders, _) = Build(database);

        await Assert.ThrowsAsync<ValidationException>(() =>
            orders.QuoteAsync(new QuoteOrderRequest { ClientId = 7, PickupAddress = "Pickup", DropoffAddress = "Dropoff" }, Admin));
        await Assert.ThrowsAsync<ValidationException>(() => orders.CreateAsync(Booking(7), Admin));
        Assert.Empty(await database.Context.Orders.ToListAsync());
        Assert.Empty(await database.Context.Invoices.ToListAsync());
        Assert.Empty(await database.Context.PricingCalculations.ToListAsync());
    }

    [Fact]
    public async Task WithoutAnyProfile_LegacyTariffIsUsed_AndInvoiceCarriesServiceCode()
    {
        using var database = new EmailTestDatabase();
        database.Context.Clients.Add(Client("Deutschland", "DE123"));
        await database.Context.SaveChangesAsync();
        var (orders, _) = Build(database);

        var booked = await orders.CreateAsync(Booking(7), Admin);

        var invoice = await database.Context.Invoices.SingleAsync();
        Assert.StartsWith("SOFLOTT-DLV-", invoice.InvoiceNumber);
        Assert.Equal(ServiceType.OnDemandDelivery, invoice.ServiceType);
        Assert.Equal(TaxTreatment.StandardGermanVat, invoice.TaxTreatment);
        Assert.Null(invoice.TaxNote);
        Assert.Equal(0.19m, invoice.VatRate);
        Assert.True(booked.VatAmount > 0);
        Assert.Null((await database.Context.Orders.SingleAsync()).PricingCalculationId);
    }

    [Fact]
    public async Task IrishClient_IsReverseCharged_WithZeroVatAndLegalNote()
    {
        using var database = new EmailTestDatabase();
        database.Context.Clients.Add(Client("Ireland"));
        await database.Context.SaveChangesAsync();
        var (orders, _) = Build(database);

        var quote = await orders.QuoteAsync(new QuoteOrderRequest { ClientId = 7, PickupAddress = "Pickup", DropoffAddress = "Dropoff" }, Admin);
        var booked = await orders.CreateAsync(Booking(7), Admin);

        Assert.Equal(TaxTreatment.ReverseChargeEu, quote.TaxTreatment);
        Assert.Equal(0m, quote.VatAmount);
        Assert.Equal(quote.NetPrice, quote.GrossPrice);
        Assert.Equal(0m, booked.VatAmount);
        var invoice = await database.Context.Invoices.SingleAsync();
        Assert.Equal(TaxTreatmentResolver.ReverseChargeNote, invoice.TaxNote);
        Assert.Equal(0m, invoice.VatRate);
    }

    [Theory]
    [InlineData("United Kingdom")]
    [InlineData("United Arab Emirates")]
    public async Task ThirdCountryClient_IsNotTaxable(string country)
    {
        using var database = new EmailTestDatabase();
        database.Context.Clients.Add(Client(country, null));
        await database.Context.SaveChangesAsync();
        var (orders, _) = Build(database);

        var booked = await orders.CreateAsync(Booking(7), Admin);

        Assert.Equal(0m, booked.VatAmount);
        var invoice = await database.Context.Invoices.SingleAsync();
        Assert.Equal(TaxTreatment.NonTaxableThirdCountry, invoice.TaxTreatment);
        Assert.Equal(TaxTreatmentResolver.NonTaxableNote, invoice.TaxNote);
    }

    [Fact]
    public async Task WithOnDemandProfile_EngineIsUsed_AndSnapshotIsStored()
    {
        using var database = new EmailTestDatabase();
        database.Context.Clients.Add(Client("Deutschland", "DE123"));
        var profile = new PricingProfile
        {
            Name = "Tariff", BusinessUnit = BusinessUnit.Express, ServiceType = ServiceType.OnDemandDelivery,
            Strategy = PricingStrategyType.RateCard, IsDefault = true, MinimumPrice = 40m,
        };
        profile.Rates.Add(new PricingProfileRate { Label = "Base fee", Unit = PricingUnit.Fixed, Rate = 10m });
        profile.Rates.Add(new PricingProfileRate { Label = "Per km", Unit = PricingUnit.Kilometre, Rate = 2m });
        database.Context.PricingProfiles.Add(profile);
        await database.Context.SaveChangesAsync();
        var (orders, _) = Build(database);

        var booked = await orders.CreateAsync(Booking(7), Admin);

        var order = await database.Context.Orders.SingleAsync();
        Assert.NotNull(order.PricingCalculationId);
        var snapshot = await database.Context.PricingCalculations.SingleAsync();
        Assert.False(snapshot.IsSimulation);
        Assert.Equal(order.Id, snapshot.OrderId);
        Assert.Equal(booked.NetPrice, snapshot.FinalNetSellingPrice);
        using var input = JsonDocument.Parse(snapshot.InputJson);
        Assert.Equal("OnDemandDelivery", input.RootElement.GetProperty("serviceType").GetString());
        Assert.Equal(order.ClientId, input.RootElement.GetProperty("clientId").GetInt32());
        var quantities = input.RootElement.GetProperty("quantities");
        Assert.Equal(order.DistanceKm, quantities.GetProperty("kilometres").GetDecimal());
        Assert.Equal(1m, quantities.GetProperty("deliveries").GetDecimal());
        Assert.True(booked.NetPrice >= 40m, "minimum price from the profile must apply");
        Assert.Contains("Base fee", snapshot.BreakdownJson);
    }

    [Fact]
    public async Task Booking_UsesClientWideProfileOverGeneralServiceProfile()
    {
        using var database = new EmailTestDatabase();
        var client = Client("Deutschland", "DE123");
        client.DefaultBaseFee = 200m;
        database.Context.Clients.Add(client);
        database.Context.PricingProfiles.AddRange(
            new PricingProfile
            {
                Name = "General", BusinessUnit = BusinessUnit.Express, ServiceType = ServiceType.OnDemandDelivery,
                Strategy = PricingStrategyType.FixedPrice, FixedPrice = 100m, IsDefault = true,
            },
            new PricingProfile
            {
                Name = "Client agreement", BusinessUnit = BusinessUnit.Express, ClientId = 7,
                Strategy = PricingStrategyType.RateCard,
                Rates = { new PricingProfileRate { Label = "Fixed", Unit = PricingUnit.Fixed, Rate = 50m } },
            });
        await database.Context.SaveChangesAsync();
        var (orders, _) = Build(database);

        var booked = await orders.CreateAsync(Booking(7), Admin);

        Assert.Equal(50m, booked.NetPrice);
        Assert.Equal(50m, (await database.Context.Invoices.SingleAsync()).NetTotal);
        var snapshot = await database.Context.PricingCalculations.SingleAsync();
        Assert.Equal(50m, snapshot.FinalNetSellingPrice);
        Assert.Equal((await database.Context.PricingProfiles.SingleAsync(p => p.Name == "Client agreement")).Id, snapshot.PricingProfileId);
    }

    [Fact]
    public async Task Simulation_IsNotPersisted_UnlessNamed()
    {
        using var database = new EmailTestDatabase();
        var profile = new PricingProfile
        {
            Name = "Dev", BusinessUnit = BusinessUnit.Digital, ServiceType = ServiceType.SoftwareDevelopment,
            Strategy = PricingStrategyType.RateCard, IsDefault = true,
        };
        profile.Rates.Add(new PricingProfileRate { Label = "Per hour", Unit = PricingUnit.Hour, Rate = 95m });
        database.Context.PricingProfiles.Add(profile);
        await database.Context.SaveChangesAsync();
        var (_, engine) = Build(database);

        var request = new CalculatePriceRequest(ServiceType.SoftwareDevelopment, null, new PricingQuantities(Hours: 10m), null, null, null, null, null, null, null);
        var unsaved = await engine.SimulateAsync(request, Admin, CancellationToken.None);
        var saved = await engine.SimulateAsync(request with { SaveAsScenarioName = "Pilot" }, Admin, CancellationToken.None);

        Assert.Null(unsaved.Id);
        Assert.Equal(950m, unsaved.Result.FinalNetSellingPrice);
        Assert.NotNull(saved.Id);
        Assert.Single(await database.Context.PricingCalculations.ToListAsync());
        Assert.True((await database.Context.PricingCalculations.SingleAsync()).IsSimulation);
    }
}

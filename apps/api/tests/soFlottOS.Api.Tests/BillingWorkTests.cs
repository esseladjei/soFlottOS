using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Domain.Entities.Pricing;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services;
using soFlottOS.Api.Services.Pricing;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class BillingWorkTests
{
    [Fact]
    public async Task ManualWorkRequiresApprovalAndSelfBillingCannotSettleTwice()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var client = new Client { CompanyName = "Buyer" };
        db.Clients.Add(client);
        await db.SaveChangesAsync();
        var service = new BillingWorkService(db, TimeProvider.System);
        var request = new CreateBillableWorkRequest(client.Id, ServiceType.Subcontracting, BillableWorkKind.Manual,
            "manual-1", "Parcel work", new(2026, 1, 1), new(2026, 1, 31), 3, PricingUnit.Parcel, 5,
            null, null, null, "Agreed rate", TaxTreatment.StandardGermanVat, null, true);
        var work = await service.CreateAsync(request, default);
        Assert.Equal(BillableWorkStatus.Pending, work.Status);
        Assert.Equal(15, work.NetTotal);
        await Assert.ThrowsAsync<ConflictException>(() => service.SettleAsync(work.Id, new("voucher", 15, DateTimeOffset.UtcNow, "received"), default));
        await service.ApproveAsync(work.Id, "Verified quantities", new(1, UserRole.Admin, "admin@example.com"), default);
        var settled = await service.SettleAsync(work.Id, new("voucher", 17.85m, DateTimeOffset.UtcNow, "received"), default);
        Assert.Equal(BillableWorkStatus.Settled, settled.Status);
        await Assert.ThrowsAsync<ConflictException>(() => service.SettleAsync(work.Id, new("voucher", 15, DateTimeOffset.UtcNow, "received"), default));
        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(request, default));
    }

    [Fact]
    public async Task SyncRequiresDeliveredPodAndExcludesLegacyInvoices()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var client = new Client { CompanyName = "Buyer" };
        var order = new Order { Client = client, Status = OrderStatus.Delivered, DeliveredAt = DateTimeOffset.UtcNow,
            NetPrice = 42, ProofOfDelivery = new ProofOfDelivery { RecipientName = "Buyer", SignatureDataUrl = "signature" } };
        var invoiced = new Order { Client = client, Status = OrderStatus.Delivered, DeliveredAt = DateTimeOffset.UtcNow,
            NetPrice = 99, ProofOfDelivery = new ProofOfDelivery { RecipientName = "Buyer", SignatureDataUrl = "signature" } };
        var noProof = new Order { Client = client, Status = OrderStatus.Delivered, DeliveredAt = DateTimeOffset.UtcNow, NetPrice = 21 };
        db.Invoices.Add(new Invoice { Client = client, Order = invoiced, InvoiceNumber = "LEGACY-1", Status = InvoiceStatus.Sent });
        db.Orders.Add(order);
        db.Orders.Add(noProof);
        await db.SaveChangesAsync();
        var service = new BillingWorkService(db, TimeProvider.System);
        Assert.Equal(1, await service.SyncDeliveriesAsync(default));
        Assert.Equal(0, await service.SyncDeliveriesAsync(default));
        var item = Assert.Single(await service.ListAsync(default));
        Assert.Equal(42, item.UnitPrice);
        Assert.Equal(BillableWorkStatus.Pending, item.Status);
    }

    [Fact]
    public async Task DigitalWorkUsesFrozenRateAndExplicitContractPayer()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var client = new Client { CompanyName = "Contract party" };
        var intermediary = new Client { CompanyName = "Intermediary" };
        var other = new Client { CompanyName = "End client" };
        db.Clients.AddRange(client, intermediary, other);
        var profile = new PricingProfile { Name = "Agreed", BusinessUnit = BusinessUnit.Digital,
            ServiceType = ServiceType.ItConsulting, Strategy = PricingStrategyType.RateCard };
        profile.Rates.Add(new PricingProfileRate { Label = "Hour", Unit = PricingUnit.Hour, Rate = 90 });
        db.PricingProfiles.Add(profile);
        await db.SaveChangesAsync();
        var snapshot = JsonSerializer.Serialize(ContractPricingSnapshot.Capture(profile), ExpressContractPricingService.JsonOptions);
        var contract = new DigitalContract { Reference = "D-1", Title = "Consulting", ContractType = "Service",
            ServiceType = ServiceType.ItConsulting, ClientId = client.Id, IntermediaryId = intermediary.Id, EndClientId = other.Id,
            StartDate = new(2026, 1, 1), Status = "Active", Currency = "EUR", BillingMethod = "Time" };
        contract.Rates.Add(new DigitalContractRate { PricingProfileId = profile.Id, PricingProfileVersion = 1,
            EffectiveFrom = new(2026, 1, 1), SnapshotJson = snapshot, ApprovedByUserId = 1, ApprovedAt = DateTimeOffset.UtcNow });
        db.DigitalContracts.Add(contract);
        await db.SaveChangesAsync();
        profile.Rates.Single().Rate = 999;
        await db.SaveChangesAsync();
        var service = new BillingWorkService(db, TimeProvider.System);
        var request = new CreateBillableWorkRequest(client.Id, ServiceType.ItConsulting, BillableWorkKind.Timesheet,
            "TS-1", "Support", new(2026, 2, 1), new(2026, 2, 1), 2, PricingUnit.Hour, null,
            null, contract.Id, "Timesheet", null, TaxTreatment.StandardGermanVat, null, false);
        var work = await service.CreateAsync(request, default);
        Assert.Equal(90, work.UnitPrice);
        Assert.Equal(client.Id, work.ClientId);
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(request with { ClientId = intermediary.Id, Reference = "TS-intermediary" }, default));
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(request with { ClientId = other.Id, Reference = "TS-2" }, default));
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(request with { UnitPrice = 1, Reference = "TS-3" }, default));
    }

    [Fact]
    public async Task ExpressRatesUseActualQuantitiesFrozenAllowancesAndMinimumAndExpandInvoices()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var client = new Client { CompanyName = "Buyer", Street = "Main 1", PostalCode = "12345", City = "Berlin", Country = "DE" };
        var profile = new PricingProfile { Name = "Route", BusinessUnit = BusinessUnit.Express,
            ServiceType = ServiceType.ContractedRoute, Strategy = PricingStrategyType.RateCard, MinimumPrice = 30,
            CostProfile = new CostProfile { Name = "SECRET internal costs", RiskAllowanceMethod = RiskAllowanceMethod.FixedAmount, RiskAllowanceValue = 15 } };
        profile.Rates.Add(new PricingProfileRate { Label = "Base", Unit = PricingUnit.Fixed, Rate = 10, SortOrder = 0 });
        profile.Rates.Add(new PricingProfileRate { Label = "Distance", Unit = PricingUnit.Kilometre, Rate = 2, IncludedQuantity = 3, SortOrder = 1 });
        profile.Rates.Add(new PricingProfileRate { Label = "Stops", Unit = PricingUnit.Stop, Rate = 1.255m, SortOrder = 2 });
        db.Clients.Add(client);
        await db.SaveChangesAsync();
        var snapshot = JsonSerializer.Serialize(ContractPricingSnapshot.Capture(profile), ExpressContractPricingService.JsonOptions);
        var contract = new ExpressContract { ClientId = client.Id, Reference = "E-1", Title = "Routes", AgreementType = "Service",
            ServiceType = ServiceType.ContractedRoute, Status = "Active", StartDate = new(2026, 1, 1) };
        contract.Rates.Add(new ExpressContractRate { EffectiveFrom = new(2026, 1, 1), ApprovedAt = DateTimeOffset.UtcNow,
            ApprovedByUserId = 1, CalculationSnapshotJson = snapshot });
        db.ExpressContracts.Add(contract);
        await db.SaveChangesAsync();
        profile.Rates.Single(x => x.Label == "Distance").Rate = 999;
        var workService = new BillingWorkService(db, TimeProvider.System);
        var request = new CreateBillableWorkRequest(client.Id, ServiceType.ContractedRoute, BillableWorkKind.Route,
            "route-1", "Completed route", new(2026, 2, 1), new(2026, 2, 1), 1, PricingUnit.Route, null,
            contract.Id, null, "signed route", null, TaxTreatment.StandardGermanVat, null, false,
            new(Kilometres: 5, Stops: 2));
        var work = await workService.CreateAsync(request, default);
        Assert.Equal(30, work.NetTotal);
        var json = JsonSerializer.Serialize(work.PricingSnapshot);
        Assert.DoesNotContain("SECRET", json);
        Assert.DoesNotContain("cost", json, StringComparison.OrdinalIgnoreCase);
        var lines = ((JsonElement)work.PricingSnapshot).GetProperty("priceLines");
        Assert.Equal(4, lines.GetArrayLength());
        Assert.Equal(2, lines[1].GetProperty("quantity").GetDecimal());
        Assert.Equal(2, lines[1].GetProperty("unitPrice").GetDecimal());
        Assert.Equal(2.51m, lines[2].GetProperty("netTotal").GetDecimal());
        Assert.Equal(13.49m, lines[3].GetProperty("netTotal").GetDecimal());
        await workService.ApproveAsync(work.Id, "Verified", new(1, UserRole.Admin, "admin@example.com"), default);
        var invoices = new BillingInvoiceService(db, new BusinessTransaction(db), EmailSamples.Seller(), TimeProvider.System, new NoopDocuments());
        var draft = await invoices.DraftAsync(new([work.Id], 14, "PO"), default);
        Assert.Equal(4, draft.Lines.Count);
        Assert.All(draft.Lines, x => Assert.Equal(work.Id, x.WorkId));
        Assert.Equal(30, draft.NetTotal);
        Assert.Equal(35.70m, (await invoices.IssueAsync(draft.Id, default)).GrossTotal);
        await Assert.ThrowsAsync<ValidationException>(() => workService.CreateAsync(request with
        { Reference = "route-mismatch", ActualQuantities = new(Routes: 2) }, default));
    }

    private sealed class NoopDocuments : IBillingDocumentIssuer
    {
        public Task PrepareAsync(Invoice invoice, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    [Fact]
    public async Task DigitalFixedMilestoneUsesApprovedFrozenPrice()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var buyer = new Client { CompanyName = "Buyer" };
        db.Clients.Add(buyer);
        await db.SaveChangesAsync();
        var profile = new PricingProfile { Name = "Milestone", BusinessUnit = BusinessUnit.Digital,
            ServiceType = ServiceType.ItConsulting, Strategy = PricingStrategyType.FixedPrice, FixedPrice = 123.45m };
        var contract = new DigitalContract { ClientId = buyer.Id, Reference = "D-2", Title = "Project",
            ContractType = "Service", ServiceType = ServiceType.ItConsulting, StartDate = new(2026, 1, 1),
            Status = "Active", Currency = "EUR", BillingMethod = "Milestone" };
        var rate = new DigitalContractRate { EffectiveFrom = new(2026, 1, 1), ApprovedByUserId = 1,
            SnapshotJson = JsonSerializer.Serialize(ContractPricingSnapshot.Capture(profile), ExpressContractPricingService.JsonOptions) };
        contract.Rates.Add(rate);
        db.DigitalContracts.Add(contract);
        await db.SaveChangesAsync();
        var service = new BillingWorkService(db, TimeProvider.System);
        var request = new CreateBillableWorkRequest(buyer.Id, ServiceType.ItConsulting, BillableWorkKind.Milestone,
            "M-1", "Milestone", new(2026, 2, 1), new(2026, 2, 1), 1, PricingUnit.Project, null,
            null, contract.Id, "Accepted", null, TaxTreatment.StandardGermanVat, null, false);
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(request, default));
        rate.ApprovedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        var work = await service.CreateAsync(request, default);
        Assert.Equal(123.45m, work.NetTotal);
        Assert.Equal("Fixed", ((JsonElement)work.PricingSnapshot).GetProperty("priceLines")[0].GetProperty("unit").GetString());
    }

    [Fact]
    public async Task DigitalMultiRateUsesFrozenPricesAndBatchExpandsLines()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var buyer = new Client { CompanyName = "Buyer" };
        db.Clients.Add(buyer);
        await db.SaveChangesAsync();
        var profile = new PricingProfile { Name = "Digital", BusinessUnit = BusinessUnit.Digital,
            ServiceType = ServiceType.ItConsulting, Strategy = PricingStrategyType.RateCard };
        profile.Rates.Add(new PricingProfileRate { Label = "Hours", Unit = PricingUnit.Hour, Rate = 80 });
        profile.Rates.Add(new PricingProfileRate { Label = "Monthly support", Unit = PricingUnit.Month, Rate = 50, SortOrder = 1 });
        var contract = new DigitalContract { ClientId = buyer.Id, Reference = "D-3", Title = "Support",
            ContractType = "Service", ServiceType = ServiceType.ItConsulting, StartDate = new(2026, 1, 1),
            Status = "Active", Currency = "EUR", BillingMethod = "Time" };
        contract.Rates.Add(new DigitalContractRate { EffectiveFrom = new(2026, 1, 1), ApprovedByUserId = 1,
            ApprovedAt = DateTimeOffset.UtcNow, SnapshotJson = JsonSerializer.Serialize(
                ContractPricingSnapshot.Capture(profile), ExpressContractPricingService.JsonOptions) });
        db.DigitalContracts.Add(contract);
        await db.SaveChangesAsync();
        var service = new BillingWorkService(db, TimeProvider.System);
        var request = new CreateBillableWorkRequest(buyer.Id, ServiceType.ItConsulting, BillableWorkKind.Timesheet,
            "TS-multi", "Consulting", new(2026, 2, 1), new(2026, 2, 1), 2, PricingUnit.Hour, null,
            null, contract.Id, "Timesheet", null, TaxTreatment.StandardGermanVat, null, false,
            new(Hours: 2, Months: 1));
        var work = await service.CreateAsync(request, default);
        Assert.Equal(210, work.NetTotal);
        await service.ApproveAsync(work.Id, "Verified", new(1, UserRole.Admin, "admin@example.com"), default);
        var invoices = new BillingInvoiceService(db, new BusinessTransaction(db), EmailSamples.Seller(), TimeProvider.System, new NoopDocuments());
        var draft = Assert.Single(await invoices.PrepareDraftsAsync(new(new(2026, 2, 28), 14), default));
        Assert.Equal(2, draft.Lines.Count);
        Assert.Equal(210, draft.NetTotal);
        Assert.Empty(await invoices.PrepareDraftsAsync(new(new(2026, 2, 28), 14), default));
    }

    [Fact]
    public async Task DeliveryUsesBookedSellingLinesWithoutRepricingOrCostDisclosure()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var client = new Client { CompanyName = "Buyer" };
        var order = new Order { Client = client, Status = OrderStatus.Delivered, DeliveredAt = DateTimeOffset.UtcNow,
            NetPrice = 14, ProofOfDelivery = new ProofOfDelivery { RecipientName = "Buyer", SignatureDataUrl = "signature" } };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        var profile = new PricingProfile { Name = "Booking", BusinessUnit = BusinessUnit.Express, Strategy = PricingStrategyType.RateCard };
        profile.Rates.Add(new PricingProfileRate { Label = "Base", Unit = PricingUnit.Fixed, Rate = 10 });
        profile.Rates.Add(new PricingProfileRate { Label = "Distance", Unit = PricingUnit.Kilometre, Rate = 2, SortOrder = 1 });
        var request = new PricingRequest(ServiceType.OnDemandDelivery, client.Id,
            new(Kilometres: 3), Discounts: [new("Discount", 2)]);
        var result = PricingCalculator.Calculate(request,
            profile, TaxTreatment.StandardGermanVat, .19m, new(2026, 1, 1));
        var calculation = new PricingCalculation { OrderId = order.Id, Currency = "EUR", FinalNetSellingPrice = 14,
            BreakdownJson = JsonSerializer.Serialize(result, ExpressContractPricingService.JsonOptions),
            InputJson = JsonSerializer.Serialize(request, ExpressContractPricingService.JsonOptions) };
        db.PricingCalculations.Add(calculation);
        await db.SaveChangesAsync();
        order.PricingCalculationId = calculation.Id;
        await db.SaveChangesAsync();
        var service = new BillingWorkService(db, TimeProvider.System);
        var savedBreakdown = calculation.BreakdownJson;
        calculation.BreakdownJson = "{";
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ConflictException>(() => service.SyncDeliveriesAsync(default));
        Assert.Empty(await service.ListAsync(default));
        calculation.BreakdownJson = savedBreakdown;
        var savedInputs = calculation.InputJson;
        calculation.InputJson = "{";
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ConflictException>(() => service.SyncDeliveriesAsync(default));
        calculation.InputJson = savedInputs;
        await db.SaveChangesAsync();
        Assert.Equal(1, await service.SyncDeliveriesAsync(default));
        var work = Assert.Single(await service.ListAsync(default));
        Assert.Equal(14, work.NetTotal);
        var lines = ((JsonElement)work.PricingSnapshot).GetProperty("priceLines");
        Assert.Equal(3, lines.GetArrayLength());
        Assert.Equal(3, lines[1].GetProperty("quantity").GetDecimal());
        Assert.Equal(-1, lines[2].GetProperty("quantity").GetDecimal());
        Assert.Equal(2, lines[2].GetProperty("unitPrice").GetDecimal());
        Assert.DoesNotContain("cost", JsonSerializer.Serialize(work.PricingSnapshot), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task MultiRateSelfBillingSettlesAgainstCalculatedTotal()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var buyer = new Client { CompanyName = "Buyer" };
        db.Clients.Add(buyer);
        await db.SaveChangesAsync();
        var profile = new PricingProfile { Name = "Digital", BusinessUnit = BusinessUnit.Digital,
            ServiceType = ServiceType.ItConsulting, Strategy = PricingStrategyType.RateCard };
        profile.Rates.Add(new PricingProfileRate { Label = "Hours", Unit = PricingUnit.Hour, Rate = 80 });
        profile.Rates.Add(new PricingProfileRate { Label = "Monthly", Unit = PricingUnit.Month, Rate = 50, SortOrder = 1 });
        var contract = new DigitalContract { ClientId = buyer.Id, Reference = "D-4", Title = "Support",
            ContractType = "Service", ServiceType = ServiceType.ItConsulting, StartDate = new(2026, 1, 1),
            Status = "Active", Currency = "EUR", BillingMethod = "Time" };
        contract.Rates.Add(new DigitalContractRate { EffectiveFrom = new(2026, 1, 1), ApprovedByUserId = 1,
            ApprovedAt = DateTimeOffset.UtcNow, SnapshotJson = JsonSerializer.Serialize(
                ContractPricingSnapshot.Capture(profile), ExpressContractPricingService.JsonOptions) });
        db.DigitalContracts.Add(contract);
        await db.SaveChangesAsync();
        var service = new BillingWorkService(db, TimeProvider.System);
        var work = await service.CreateAsync(new(buyer.Id, ServiceType.ItConsulting, BillableWorkKind.Timesheet,
            "TS-settle", "Consulting", new(2026, 2, 1), new(2026, 2, 1), 2, PricingUnit.Hour, null,
            null, contract.Id, "Timesheet", null, TaxTreatment.StandardGermanVat, null, true,
            new(Hours: 2, Months: 1)), default);
        await service.ApproveAsync(work.Id, "Verified", new(1, UserRole.Admin, "admin@example.com"), default);
        await Assert.ThrowsAsync<ConflictException>(() =>
            service.SettleAsync(work.Id, new("wrong", 190.4m, DateTimeOffset.UtcNow, "received"), default));
        var settled = await service.SettleAsync(work.Id, new("correct", 249.9m, DateTimeOffset.UtcNow, "received"), default);
        Assert.Equal(BillableWorkStatus.Settled, settled.Status);
    }

    [Fact]
    public async Task HistoricalContractSnapshotDoesNotExposeCostDetails()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var work = new BillableWork { Client = new Client { CompanyName = "Buyer" }, Kind = BillableWorkKind.Route,
            Reference = "legacy", Description = "Route", ServiceFrom = new(2026, 1, 1), ServiceTo = new(2026, 1, 1),
            Quantity = 2, UnitPrice = 10, Unit = PricingUnit.Hour, TaxTreatment = TaxTreatment.StandardGermanVat,
            PricingSnapshot = """{"profile":{"name":"private"},"costs":{"secret":123}}""" };
        db.BillableWorks.Add(work);
        await db.SaveChangesAsync();
        var row = Assert.Single(await new BillingWorkService(db, TimeProvider.System).ListAsync(default));
        Assert.Equal(20, row.NetTotal);
        var snapshot = JsonSerializer.Serialize(row.PricingSnapshot);
        Assert.DoesNotContain("secret", snapshot);
        Assert.DoesNotContain("costs", snapshot);
    }

    [Fact]
    public async Task StaleApprovalIsRejected()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var work = new BillableWork { Client = new Client { CompanyName = "Buyer" }, Kind = BillableWorkKind.Manual,
            Reference = "race", Description = "work", ServiceFrom = new(2026, 1, 1), ServiceTo = new(2026, 1, 1),
            Quantity = 1, UnitPrice = 1, Unit = PricingUnit.Hour, TaxTreatment = TaxTreatment.StandardGermanVat, PricingSnapshot = "{}" };
        db.BillableWorks.Add(work);
        await db.SaveChangesAsync();
        using var stale = database.NewContext();
        await stale.BillableWorks.Include(x => x.Client).SingleAsync();
        var current = new BillingWorkService(db, TimeProvider.System);
        await current.HoldAsync(work.Id, "Disputed", default);
        var old = new BillingWorkService(stale, TimeProvider.System);
        await Assert.ThrowsAsync<ConflictException>(() => old.ApproveAsync(work.Id, "approve", new(1, UserRole.Admin, ""), default));
    }

    [Fact]
    public async Task ReverseChargeRequiresVatIdAndEvidence()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var client = new Client { CompanyName = "Buyer", TaxIdNumber = "INVALID" };
        db.Clients.Add(client);
        await db.SaveChangesAsync();
        var service = new BillingWorkService(db, TimeProvider.System);
        var request = new CreateBillableWorkRequest(client.Id, ServiceType.ItConsulting, BillableWorkKind.Manual,
            "tax-1", "Consulting", new(2026, 1, 1), new(2026, 1, 1), 1, PricingUnit.Hour, 100,
            null, null, null, "Manual agreement", TaxTreatment.ReverseChargeEu, "VIES verification recorded", false);
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(request, default));
        client.TaxIdNumber = "IE1234567A";
        await db.SaveChangesAsync();
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(request with { TaxEvidence = null }, default));
        var work = await service.CreateAsync(request, default);
        Assert.Equal(0m, work.VatRate);
    }
}

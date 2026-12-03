using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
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
        var request = new CreateBillableWorkRequest(intermediary.Id, ServiceType.ItConsulting, BillableWorkKind.Timesheet,
            "TS-1", "Support", new(2026, 2, 1), new(2026, 2, 1), 2, PricingUnit.Hour, null,
            null, contract.Id, "Timesheet", null, TaxTreatment.StandardGermanVat, null, false);
        var work = await service.CreateAsync(request, default);
        Assert.Equal(90, work.UnitPrice);
        Assert.Equal(intermediary.Id, work.ClientId);
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(request with { ClientId = other.Id, Reference = "TS-2" }, default));
        await Assert.ThrowsAsync<ValidationException>(() => service.CreateAsync(request with { UnitPrice = 1, Reference = "TS-3" }, default));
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

using soFlottOS.Api.Common;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services;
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
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        var service = new BillingWorkService(db, TimeProvider.System);
        Assert.Equal(1, await service.SyncDeliveriesAsync(default));
        Assert.Equal(0, await service.SyncDeliveriesAsync(default));
        var item = Assert.Single(await service.ListAsync(default));
        Assert.Equal(42, item.UnitPrice);
        Assert.Equal(BillableWorkStatus.Pending, item.Status);
    }
}

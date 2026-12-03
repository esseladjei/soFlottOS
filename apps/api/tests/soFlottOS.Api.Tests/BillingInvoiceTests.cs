using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class BillingInvoiceTests
{
    private sealed class Documents : IBillingDocumentIssuer
    {
        public Task PrepareAsync(Invoice invoice, CancellationToken cancellationToken) => Task.CompletedTask;
    }

    [Fact]
    public async Task DraftReservesWorkAndVoidReleasesIt()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var client = new Client { CompanyName = "Buyer" };
        var work = new BillableWork { Client = client, Kind = BillableWorkKind.Manual, Reference = "x", Description = "work",
            ServiceFrom = new(2026, 1, 1), ServiceTo = new(2026, 1, 31), Quantity = 2, UnitPrice = 10,
            Unit = PricingUnit.Hour, VatRate = .19m, Status = BillableWorkStatus.Approved, PricingSnapshot = "{}" };
        db.BillableWorks.Add(work);
        await db.SaveChangesAsync();
        var service = new BillingInvoiceService(db, new BusinessTransaction(db), new InvoicingOptions(), TimeProvider.System, new Documents());
        var draft = await service.DraftAsync(new([work.Id], 14, null), default);
        Assert.Null(draft.InvoiceNumber);
        Assert.Equal(23.8m, draft.GrossTotal);
        await Assert.ThrowsAsync<ConflictException>(() => service.DraftAsync(new([work.Id], 14, null), default));
        await service.VoidDraftAsync(draft.Id, default);
        Assert.Equal(BillableWorkStatus.Approved, work.Status);
        Assert.Null(work.InvoiceId);
        var replacement = await service.DraftAsync(new([work.Id], 14, null), default);
        Assert.NotEqual(draft.Id, replacement.Id);
    }
}

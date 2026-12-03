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
    private sealed class Documents(bool fail = false) : IBillingDocumentIssuer
    {
        public Task PrepareAsync(Invoice invoice, CancellationToken cancellationToken) =>
            fail ? Task.FromException(new InvalidOperationException("Document validation failed")) : Task.CompletedTask;
    }

    [Fact]
    public async Task DraftReservesWorkAndVoidReleasesIt()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var client = new Client { CompanyName = "Buyer" };
        var work = new BillableWork { Client = client, Kind = BillableWorkKind.Manual, Reference = "x", Description = "work",
            ServiceFrom = new(2026, 1, 1), ServiceTo = new(2026, 1, 31), Quantity = 2, UnitPrice = 10,
            Unit = PricingUnit.Hour, VatRate = .19m, TaxTreatment = TaxTreatment.StandardGermanVat, Status = BillableWorkStatus.Approved, PricingSnapshot = "{}" };
        db.BillableWorks.Add(work);
        await db.SaveChangesAsync();
        var service = new BillingInvoiceService(db, new BusinessTransaction(db), new InvoicingOptions(), TimeProvider.System, new Documents());
        var draft = await service.DraftAsync(new([work.Id], 14, "PO"), default);
        Assert.Null(draft.InvoiceNumber);
        Assert.Equal(23.8m, draft.GrossTotal);
        await Assert.ThrowsAsync<ConflictException>(() => service.DraftAsync(new([work.Id], 14, "PO"), default));
        await service.VoidDraftAsync(draft.Id, default);
        Assert.Equal(BillableWorkStatus.Approved, work.Status);
        Assert.Null(work.InvoiceId);
        var replacement = await service.DraftAsync(new([work.Id], 14, "PO"), default);
        Assert.NotEqual(draft.Id, replacement.Id);
    }

    [Fact]
    public async Task IssueFreezesPartiesAndPaymentsAndCorrectionAreLinked()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var client = new Client { CompanyName = "Buyer", Street = "Main 1", PostalCode = "12345", City = "Berlin", Country = "DE" };
        var work = new BillableWork { Client = client, Kind = BillableWorkKind.Manual, Reference = "issue", Description = "work",
            ServiceFrom = new(2026, 1, 1), ServiceTo = new(2026, 1, 31), Quantity = 2, UnitPrice = 10,
            Unit = PricingUnit.Hour, VatRate = .19m, TaxTreatment = TaxTreatment.StandardGermanVat, Status = BillableWorkStatus.Approved, PricingSnapshot = "{}" };
        db.BillableWorks.Add(work);
        await db.SaveChangesAsync();
        var service = new BillingInvoiceService(db, new BusinessTransaction(db), EmailSamples.Seller(), TimeProvider.System, new Documents());
        var draft = await service.DraftAsync(new([work.Id], 14, "PO"), default);
        var issued = await service.IssueAsync(draft.Id, default);
        Assert.NotNull(issued.InvoiceNumber);
        Assert.Equal(InvoiceStatus.Sent, issued.Status);
        client.CompanyName = "Changed";
        await db.SaveChangesAsync();
        Assert.Equal("Buyer", (await service.GetAsync(draft.Id, default)).Buyer!.CompanyName);
        var partial = await service.PaymentAsync(draft.Id, new(5, "bank-1", DateTimeOffset.UtcNow), default);
        Assert.Equal(18.8m, partial.Balance);
        await Assert.ThrowsAsync<ConflictException>(() => service.PaymentAsync(draft.Id, new(5, "bank-1", DateTimeOffset.UtcNow), default));
        var paid = await service.PaymentAsync(draft.Id, new(18.8m, "bank-2", DateTimeOffset.UtcNow), default);
        Assert.Equal(InvoiceStatus.Paid, paid.Status);
        var credit = await service.CreditAsync(draft.Id, new("Correction"), default);
        Assert.Equal(-23.8m, credit.GrossTotal);
        Assert.Equal(draft.Id, credit.CorrectionOfId);
        Assert.Equal("Buyer", (await service.IssueAsync(credit.Id, default)).Buyer!.CompanyName);
    }

    [Fact]
    public async Task FailedDocumentGenerationRollsBackIssueAndNumber()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var work = new BillableWork { Client = new Client { CompanyName = "Buyer", Street = "Main 1", PostalCode = "12345", City = "Berlin", Country = "DE" },
            Kind = BillableWorkKind.Manual, Reference = "failure", Description = "work",
            ServiceFrom = new(2026, 1, 1), ServiceTo = new(2026, 1, 1), Quantity = 1, UnitPrice = 10,
            Unit = PricingUnit.Hour, VatRate = .19m, TaxTreatment = TaxTreatment.StandardGermanVat, Status = BillableWorkStatus.Approved, PricingSnapshot = "{}" };
        db.BillableWorks.Add(work);
        await db.SaveChangesAsync();
        var service = new BillingInvoiceService(db, new BusinessTransaction(db), EmailSamples.Seller(), TimeProvider.System, new Documents(true));
        var draft = await service.DraftAsync(new([work.Id], 14, "PO"), default);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.IssueAsync(draft.Id, default));
        db.ChangeTracker.Clear();
        var stored = await service.GetAsync(draft.Id, default);
        Assert.Equal(InvoiceStatus.Draft, stored.Status);
        Assert.Null(stored.InvoiceNumber);
        Assert.Empty(db.BillingNumberCounters);
    }
}

using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using Microsoft.EntityFrameworkCore;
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
        Assert.True(draft.PartyDetailsProvisional);
        Assert.Equal("Buyer", draft.Buyer!.CompanyName);
        Assert.NotNull(draft.Issuer);
        var issued = await service.IssueAsync(draft.Id, default);
        Assert.NotNull(issued.InvoiceNumber);
        Assert.Equal(InvoiceStatus.Sent, issued.Status);
        Assert.False(issued.PartyDetailsProvisional);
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
        Assert.Equal(-23.8m, (await service.GetAsync(draft.Id, default)).Balance);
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

    [Fact]
    public async Task ClientReadsOnlyOwnIssuedInvoices()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var buyer = new Client { CompanyName = "Buyer", User = new User { Email = "buyer@example.com", FullName = "Buyer", PasswordHash = "hash", Role = UserRole.Client },
            Street = "Main 1", PostalCode = "12345", City = "Berlin", Country = "DE" };
        var work = new BillableWork { Client = buyer, Kind = BillableWorkKind.Manual, Reference = "access", Description = "work",
            ServiceFrom = new(2026, 1, 1), ServiceTo = new(2026, 1, 1), Quantity = 1, UnitPrice = 10,
            Unit = PricingUnit.Hour, VatRate = .19m, TaxTreatment = TaxTreatment.StandardGermanVat,
            Status = BillableWorkStatus.Approved, PricingSnapshot = "{}" };
        db.BillableWorks.Add(work);
        await db.SaveChangesAsync();
        var service = new BillingInvoiceService(db, new BusinessTransaction(db), EmailSamples.Seller(), TimeProvider.System, new Documents());
        var owner = new CurrentUser(buyer.User!.Id, UserRole.Client, buyer.User.Email);
        var stranger = new CurrentUser(buyer.User.Id + 100, UserRole.Client, "");
        var draft = await service.DraftAsync(new([work.Id], 14, "PO"), default);
        Assert.Empty(await service.ListMineAsync(owner, default));
        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetAuthorizedAsync(draft.Id, owner, default));
        await service.IssueAsync(draft.Id, default);
        Assert.Single(await service.ListMineAsync(owner, default));
        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetAuthorizedAsync(draft.Id, stranger, default));
    }

    [Fact]
    public async Task ClientFindsIssuedSharedInvoiceByOrderWithoutAccessingOtherCustomersOrders()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var buyer = new Client
        {
            CompanyName = "Buyer",
            User = new User
            {
                Email = "order-buyer@example.com", FullName = "Buyer", PasswordHash = "hash",
                Role = UserRole.Client
            }
        };
        var order = new Order { Client = buyer, PickupAddress = "A", DropoffAddress = "B" };
        db.Orders.Add(order);
        await db.SaveChangesAsync();

        var invoice = new Invoice
        {
            Client = buyer, IsSharedBilling = true, Status = InvoiceStatus.Draft, GrossTotal = 119m
        };
        db.Invoices.Add(invoice);
        await db.SaveChangesAsync();
        db.BillableWorks.Add(new BillableWork
        {
            Client = buyer, Kind = BillableWorkKind.Delivery, Reference = $"order:{order.Id}",
            Description = "Delivery", ServiceFrom = new(2026, 1, 1), ServiceTo = new(2026, 1, 1),
            Quantity = 1, Unit = PricingUnit.Delivery, InvoiceId = invoice.Id,
            Status = BillableWorkStatus.Allocated
        });
        await db.SaveChangesAsync();

        var service = new BillingInvoiceService(db, new BusinessTransaction(db), EmailSamples.Seller(),
            TimeProvider.System, new Documents());
        var owner = new CurrentUser(buyer.User!.Id, UserRole.Client, buyer.User.Email);
        Assert.Null(await service.GetForOrderAsync(order.Id, owner, default));

        invoice.Status = InvoiceStatus.Sent;
        invoice.InvoiceNumber = "SOFLOTT-BILL-2026-0001";
        await db.SaveChangesAsync();
        var result = await service.GetForOrderAsync(order.Id, owner, default);
        Assert.Equal(invoice.Id, result!.Id);
        await Assert.ThrowsAsync<ForbiddenException>(() => service.GetForOrderAsync(
            order.Id, new CurrentUser(owner.UserId + 100, UserRole.Client, "other@example.com"), default));
    }

    [Fact]
    public async Task BatchGroupsEligibleWorkAndIsIdempotent()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var first = new Client { CompanyName = "First" };
        var second = new Client { CompanyName = "Second" };
        BillableWork Work(Client client, string reference, TaxTreatment tax, BillableWorkStatus status, bool selfBilling = false) =>
            new() { Client = client, Reference = reference, Kind = BillableWorkKind.Manual, Description = "work",
                ServiceFrom = new(2026, 1, 1), ServiceTo = new(2026, 1, 1), Quantity = 1, UnitPrice = 10,
                Unit = PricingUnit.Hour, VatRate = tax == TaxTreatment.StandardGermanVat ? .19m : 0,
                TaxTreatment = tax, Status = status, SelfBilling = selfBilling, PricingSnapshot = "{}" };
        db.BillableWorks.AddRange(Work(first, "one", TaxTreatment.StandardGermanVat, BillableWorkStatus.Approved),
            Work(first, "two", TaxTreatment.StandardGermanVat, BillableWorkStatus.Approved),
            Work(first, "three", TaxTreatment.ReverseChargeEu, BillableWorkStatus.Approved),
            Work(second, "four", TaxTreatment.StandardGermanVat, BillableWorkStatus.Approved),
            Work(first, "held", TaxTreatment.StandardGermanVat, BillableWorkStatus.Held),
            Work(first, "self", TaxTreatment.StandardGermanVat, BillableWorkStatus.Approved, true));
        await db.SaveChangesAsync();
        var service = new BillingInvoiceService(db, new BusinessTransaction(db), EmailSamples.Seller(), TimeProvider.System, new Documents());
        var result = await service.PrepareDraftsAsync(new(new(2026, 1, 31), 14), default);
        Assert.Equal(3, result.Count);
        Assert.Equal(4, result.Sum(x => x.Lines.Count));
        Assert.All(result, x => Assert.Null(x.BuyerReference));
        Assert.Empty(await service.PrepareDraftsAsync(new(new(2026, 1, 31), 14), default));
        await Assert.ThrowsAsync<ValidationException>(() => service.IssueAsync(result[0].Id, default));
        var updated = await service.UpdateBuyerReferenceAsync(result[0].Id, new("PO-123"), default);
        Assert.Equal("PO-123", updated.BuyerReference);
    }

    [Fact]
    public async Task StaleReservationRollsBackEntireDraft()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var work = new BillableWork { Client = new Client { CompanyName = "Buyer" },
            Kind = BillableWorkKind.Manual, Reference = "reservation-race", Description = "work",
            ServiceFrom = new(2026, 1, 1), ServiceTo = new(2026, 1, 1), Quantity = 1, UnitPrice = 10,
            Unit = PricingUnit.Hour, VatRate = .19m, TaxTreatment = TaxTreatment.StandardGermanVat,
            Status = BillableWorkStatus.Approved, PricingSnapshot = "{}" };
        db.BillableWorks.Add(work);
        await db.SaveChangesAsync();
        using var stale = database.NewContext();
        await stale.BillableWorks.Include(x => x.Client).SingleAsync();
        var first = new BillingInvoiceService(db, new BusinessTransaction(db), EmailSamples.Seller(), TimeProvider.System, new Documents());
        var second = new BillingInvoiceService(stale, new BusinessTransaction(stale), EmailSamples.Seller(), TimeProvider.System, new Documents());
        await first.DraftAsync(new([work.Id], 14, "PO"), default);
        await Assert.ThrowsAsync<ConflictException>(() => second.DraftAsync(new([work.Id], 14, "PO"), default));
        Assert.Equal(1, await db.Invoices.CountAsync());
    }
}

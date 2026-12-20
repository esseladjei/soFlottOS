using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services;
using soFlottOS.Api.Services.BillingDocuments;
using soFlottOS.Api.Services.Email;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class BillingDocumentDeliveryTests
{
    private static readonly CurrentUser Admin = new(1, UserRole.Admin, "admin@example.com");

    [Fact]
    public async Task IssuanceArchivesExactValidatedBytesAndCreditReferencesOriginal()
    {
        using var database = new EmailTestDatabase();
        var (invoices, engine, draft) = await DraftAsync(database.Context);
        var issued = await invoices.IssueAsync(draft.Id, default);
        var files = await database.Context.BillingArtifacts.OrderBy(x => x.Format).ToListAsync();
        Assert.Equal(2, files.Count);
        Assert.All(files, file => Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(file.Content)), file.Sha256));
        Assert.Equal("Frozen seller UG", engine.Data!.Seller.Name);
        Assert.Equal(issued.NetTotal, engine.Data.Lines.Sum(x => x.NetTotal));
        var credit = await invoices.CreditAsync(issued.Id, new("Full cancellation"), default);
        await invoices.IssueAsync(credit.Id, default);
        Assert.Equal(issued.InvoiceNumber, engine.Data.CorrectionOf);
        Assert.Equal(issued.NetTotal, engine.Data.Lines.Sum(x => x.NetTotal));
        Assert.All(engine.Data.Lines, line => Assert.True(line.UnitPrice > 0));
        Assert.Equal(4, await database.Context.BillingArtifacts.CountAsync());
    }

    [Fact]
    public async Task DownloadsEnforceOwnershipAndNeverRegenerateOrIgnoreCorruption()
    {
        using var database = new EmailTestDatabase();
        var (invoices, engine, draft) = await DraftAsync(database.Context);
        var delivery = Delivery(database.Context, invoices);
        await Assert.ThrowsAsync<ConflictException>(() => delivery.DownloadAsync(draft.Id, "pdf", Admin, default));
        await invoices.IssueAsync(draft.Id, default);
        var buyer = await database.Context.Clients.Include(x => x.User).SingleAsync();
        var owner = new CurrentUser(buyer.User!.Id, UserRole.Client, buyer.User.Email);
        Assert.Equal("%PDF-test-archived",
            Encoding.ASCII.GetString((await delivery.DownloadAsync(draft.Id, "pdf", owner, default)).Content));
        await Assert.ThrowsAsync<ForbiddenException>(() => delivery.DownloadAsync(draft.Id, "xml",
            new(owner.UserId + 100, UserRole.Client, ""), default));
        await Assert.ThrowsAsync<ForbiddenException>(() => delivery.DownloadAsync(draft.Id, "xml",
            new(owner.UserId, UserRole.Driver, ""), default));
        await Assert.ThrowsAsync<NotFoundException>(() => delivery.DownloadAsync(draft.Id, "exe", Admin, default));
        Assert.Equal(1, engine.Calls);
        var artifact = await database.Context.BillingArtifacts.SingleAsync(x => x.Format == "pdf");
        artifact.Content = "changed"u8.ToArray();
        await database.Context.SaveChangesAsync();
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            delivery.DownloadAsync(draft.Id, "pdf", Admin, default));
        Assert.Equal(1, engine.Calls);
    }

    [Fact]
    public async Task DispatchUsesImmutableArtifactsAndDeduplicatesRetriesWithoutPretendingSent()
    {
        using var database = new EmailTestDatabase();
        var (invoices, engine, draft) = await DraftAsync(database.Context);
        await invoices.IssueAsync(draft.Id, default);
        var delivery = Delivery(database.Context, invoices);
        var sent = await delivery.SendAsync(draft.Id, new("Accounts@Example.com"), Admin, default);
        var retry = await delivery.SendAsync(draft.Id, new("accounts@example.com"), Admin, default);
        Assert.Equal(sent.Id, retry.Id);
        Assert.Equal(EmailMessageStatus.Pending, sent.Status);
        Assert.Null(sent.SentAt);
        var row = await database.Context.EmailMessages.SingleAsync();
        var content = JsonSerializer.Deserialize<EmailContent>(row.ContentJson)!;
        Assert.Contains("Frozen seller UG", content.Html);
        Assert.DoesNotContain("soFlott GmbH", content.Html);
        Assert.Contains("electronic invoice", content.Text);
        Assert.DoesNotContain("/client/orders/", content.Html);
        Assert.Collection(content.Attachments,
            pdf => Assert.Equal("%PDF-test-archived", Encoding.ASCII.GetString(Convert.FromBase64String(pdf.Content))),
            xml => Assert.Equal("<validated-invoice />",
                Encoding.UTF8.GetString(Convert.FromBase64String(xml.Content))));
        Assert.Single(await delivery.DispatchesAsync(draft.Id, Admin, default));
        Assert.Equal(1, engine.Calls);
    }

    [Fact]
    public async Task DispatchDisabledInvalidOrUnauthorizedNeverQueuesMail()
    {
        using var database = new EmailTestDatabase();
        var (invoices, _, draft) = await DraftAsync(database.Context);
        await invoices.IssueAsync(draft.Id, default);
        var delivery = Delivery(database.Context, invoices);
        await Assert.ThrowsAsync<ValidationException>(() =>
            delivery.SendAsync(draft.Id, new("not-a-mailbox"), Admin, default));
        await Assert.ThrowsAsync<ForbiddenException>(() => delivery.SendAsync(draft.Id, new("accounts@example.com"),
            new(99, UserRole.Client, ""), default));
        var disabled = Delivery(database.Context, invoices, new() { Enabled = false });
        await Assert.ThrowsAsync<ConflictException>(() =>
            disabled.SendAsync(draft.Id, new("accounts@example.com"), Admin, default));
        Assert.Empty(await database.Context.EmailMessages.ToListAsync());
    }

    [Fact]
    public async Task MissingRequiredReferenceBlocksIssuanceBeforeEngineRuns()
    {
        using var database = new EmailTestDatabase();
        var (invoices, engine, draft) = await DraftAsync(database.Context);
        (await database.Context.Invoices.SingleAsync()).BuyerReference = null;
        await database.Context.SaveChangesAsync();
        await Assert.ThrowsAsync<ValidationException>(() => invoices.IssueAsync(draft.Id, default));
        Assert.Equal(0, engine.Calls);
        database.Context.ChangeTracker.Clear();
        Assert.Null((await database.Context.Invoices.SingleAsync()).InvoiceNumber);
        Assert.Empty(await database.Context.BillingArtifacts.ToListAsync());
    }

    private static BillingDocumentDeliveryService Delivery(AppDbContext db, BillingInvoiceService invoices,
        EmailOptions? options = null) =>
        new(db, invoices, options ?? EmailSamples.Options(),
            new EmailTemplateRenderer(EmailSamples.Options(), EmailSamples.Seller()));

    private static async Task<(BillingInvoiceService Invoices, Engine Engine, BillingInvoiceResponse Draft)> DraftAsync(
        AppDbContext db)
    {
        var buyer = new Client
        {
            CompanyName = "Customer", Street = "Main Street 2", City = "Berlin", PostalCode = "10115", Country = "DE",
            Email = "accounts@example.com",
            User = new()
            {
                Email = "owner@example.com", FullName = "Customer", PasswordHash = "hash", Role = UserRole.Client,
                PreferredLocale = "en"
            }
        };
        var work = new BillableWork
        {
            Client = buyer, Kind = BillableWorkKind.Manual, ServiceType = ServiceType.ItConsulting,
            Reference = "approved-time", Description = "Approved API integration", Quantity = 2m,
            Unit = PricingUnit.Hour, UnitPrice = 100m, VatRate = .19m, TaxTreatment = TaxTreatment.StandardGermanVat,
            ServiceFrom = new(2026, 12, 1), ServiceTo = new(2026, 12, 2), Status = BillableWorkStatus.Approved,
            PricingSnapshot = "{}"
        };
        db.BillableWorks.Add(work);
        await db.SaveChangesAsync();
        var engine = new Engine();
        var invoices = new BillingInvoiceService(db, new BusinessTransaction(db), EmailSamples.Seller(),
            new FixedEmailClock(new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero)), new BillingDocumentIssuer(db, engine));
        await invoices.SaveSettingsAsync(new(0, new("Frozen seller UG", "Seller Street 1", "Berlin", "10115", "DE",
            "12/345/67890", "DE123456789", "invoice@example.com", "+493012345", "DE89370400440532013000",
            "COBADEFFXXX", "Test Bank", "Berlin", "HRB 12345", "Max Muster")), default);
        var draft = await invoices.DraftAsync(new([work.Id], 14, "PO-123"), default);
        return (invoices, engine, draft);
    }

    private sealed class Engine : IInvoiceDocumentEngine
    {
        public int Calls { get; private set; }
        public InvoiceDocumentData? Data { get; private set; }

        public Task<ValidatedInvoiceFiles> GenerateAsync(InvoiceDocumentData data, CancellationToken ct)
        {
            Calls++;
            Data = data;
            return Task.FromResult(new ValidatedInvoiceFiles("<validated-invoice />"u8.ToArray(),
                "%PDF-test-archived"u8.ToArray(), "<validation><summary status=\"valid\"/></validation>",
                "<validation><summary status=\"valid\"/></validation>"));
        }
    }
}
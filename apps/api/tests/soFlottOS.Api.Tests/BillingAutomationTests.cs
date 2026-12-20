using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Services;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class BillingAutomationTests
{
    [Fact]
    public async Task RepeatedPreparationCreatesOnlyDraftsForApprovedWorkAndNeverIssues()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var approved = Work("approved", BillableWorkStatus.Approved);
        var pending = Work("pending", BillableWorkStatus.Pending);
        var held = Work("held", BillableWorkStatus.Held);
        var selfBilling = Work("self", BillableWorkStatus.Approved);
        selfBilling.SelfBilling = true;
        db.BillableWorks.AddRange(approved, pending, held, selfBilling);
        await db.SaveChangesAsync();
        var services = new ServiceCollection();
        services.AddScoped(_ => database.NewContext());
        services.AddSingleton(EmailSamples.Seller());
        services.AddSingleton<TimeProvider>(new FixedEmailClock(new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero)));
        services.AddScoped<IBusinessTransaction, BusinessTransaction>();
        services.AddScoped<IBillingDocumentIssuer, NeverIssue>();
        services.AddScoped<BillingWorkService>();
        services.AddScoped<BillingInvoiceService>();
        using var provider = services.BuildServiceProvider();
        var worker = new BillingAutomationWorker(provider.GetRequiredService<IServiceScopeFactory>(),
            new() { Enabled = true }, provider.GetRequiredService<TimeProvider>(),
            NullLogger<BillingAutomationWorker>.Instance);
        await worker.RunOnceAsync(default);
        await worker.RunOnceAsync(default);
        db.ChangeTracker.Clear();
        var invoice = await db.Invoices.SingleAsync();
        Assert.Equal(InvoiceStatus.Draft, invoice.Status);
        Assert.Null(invoice.InvoiceNumber);
        Assert.Null(invoice.BuyerReference);
        Assert.Null((await db.BillableWorks.SingleAsync(x => x.Id == pending.Id)).InvoiceId);
        Assert.Null((await db.BillableWorks.SingleAsync(x => x.Id == held.Id)).InvoiceId);
        Assert.Null((await db.BillableWorks.SingleAsync(x => x.Id == selfBilling.Id)).InvoiceId);
        Assert.Empty(await db.BillingNumberCounters.ToListAsync());
        Assert.Empty(await db.EmailMessages.ToListAsync());
        Assert.Empty(await db.BillingArtifacts.ToListAsync());
    }

    [Fact]
    public void AutomationIsDisabledByDefaultAndRejectsUnsafePollingOptions()
    {
        Assert.False(new BillingAutomationOptions().Enabled);
        Assert.Throws<InvalidOperationException>(() =>
            new BillingAutomationOptions { PollingIntervalSeconds = 1 }.Validate());
        Assert.Throws<InvalidOperationException>(() =>
            new BillingAutomationOptions { PaymentTermsDays = 0 }.Validate());
    }

    private static BillableWork Work(string reference, BillableWorkStatus status) => new()
    {
        Client = new() { CompanyName = "Customer" }, Kind = BillableWorkKind.Manual,
        ServiceType = ServiceType.ItConsulting,
        Reference = reference, Description = "Completed engineering", Quantity = 1, Unit = PricingUnit.Hour,
        UnitPrice = 100,
        VatRate = .19m, TaxTreatment = TaxTreatment.StandardGermanVat, ServiceFrom = new(2026, 1, 1),
        ServiceTo = new(2026, 1, 1),
        Status = status, PricingSnapshot = "{}"
    };

    private sealed class NeverIssue : IBillingDocumentIssuer
    {
        public Task PrepareAsync(Invoice invoice, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Automation must never issue an invoice.");
    }
}
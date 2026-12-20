using soFlottOS.Api.Data.Repositories;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class InvoiceRepositoryTests
{
    [Fact]
    public async Task DashboardTotalsExcludeUnissuedSharedInvoicesAndUsePositiveBalances()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var client = new Client { CompanyName = "Buyer" };
        var now = DateTimeOffset.UtcNow;
        var original = new Invoice
        {
            Client = client, IsSharedBilling = true, Status = InvoiceStatus.Sent,
            NetTotal = 100m, GrossTotal = 119m, IssuedAt = now
        };
        db.Invoices.AddRange(
            original,
            new Invoice
            {
                Client = client, IsSharedBilling = true, Status = InvoiceStatus.Draft,
                NetTotal = 500m, GrossTotal = 595m, IssuedAt = now
            },
            new Invoice
            {
                Client = client, IsSharedBilling = true, Status = InvoiceStatus.Cancelled,
                NetTotal = 500m, GrossTotal = 595m, IssuedAt = now
            },
            new Invoice
            {
                Client = client, Status = InvoiceStatus.Sent, NetTotal = 25m, GrossTotal = 30m, IssuedAt = now
            },
            new Invoice
            {
                Client = client, Status = InvoiceStatus.Paid, NetTotal = 60m, GrossTotal = 70m, IssuedAt = now
            });
        await db.SaveChangesAsync();
        db.BillingPayments.Add(new BillingPayment
        {
            InvoiceId = original.Id, Amount = 50m, Reference = "partial", PaidAt = now
        });
        db.Invoices.Add(new Invoice
        {
            Client = client, IsSharedBilling = true, Status = InvoiceStatus.Sent,
            CorrectionOfId = original.Id, NetTotal = -20m, GrossTotal = -20m, IssuedAt = now
        });
        await db.SaveChangesAsync();

        var repository = new InvoiceRepository(db);

        Assert.Equal(199m, await repository.SumGrossIssuedSinceAsync(now.AddDays(-1)));
        Assert.Equal(165m, await repository.SumNetIssuedSinceAsync(now.AddDays(-1)));
        Assert.Equal(79m, await repository.SumOutstandingGrossAsync());
        Assert.Equal(2, await repository.CountOutstandingAsync());
    }
}

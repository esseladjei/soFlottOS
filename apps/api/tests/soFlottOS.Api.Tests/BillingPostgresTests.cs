using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Npgsql;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Services;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class BillingPostgresTests
{
    [PostgresBillingFact]
    public async Task MigrationsAndConcurrentWorkReservationAreSafeOnPostgres()
    {
        await using var seed = Context();
        await seed.Database.MigrateAsync();
        Assert.Empty(await seed.Database.GetPendingMigrationsAsync());
        var work = Work();
        seed.BillableWorks.Add(work);
        await seed.SaveChangesAsync();
        var barrier = new SaveBarrier();
        await using var first = Context(barrier);
        await using var second = Context(barrier);
        var attempts = await Task.WhenAll(Reserve(first, work.Id), Reserve(second, work.Id));
        Assert.Single(attempts, x => x);
        seed.ChangeTracker.Clear();
        var stored = await seed.BillableWorks.SingleAsync(x => x.Id == work.Id);
        Assert.NotNull(stored.InvoiceId);
        Assert.Equal(BillableWorkStatus.Allocated, stored.Status);
        Assert.Equal(1, await seed.BillingLines.CountAsync(x => x.WorkId == work.Id));
    }

    [PostgresBillingFact]
    public async Task ConcurrentIssuanceRollsBackConflictingNumberAndCanBeRetried()
    {
        await using var seed = Context();
        await seed.Database.MigrateAsync();
        var works = new[] { Work(), Work() };
        seed.BillableWorks.AddRange(works);
        await seed.SaveChangesAsync();
        var service = Service(seed, new Documents());
        var draft1 = await service.DraftAsync(new([works[0].Id], 14, "CONCURRENT-A"), default);
        var draft2 = await service.DraftAsync(new([works[1].Id], 14, "CONCURRENT-B"), default);
        var year = BusinessTime.ToLocal(DateTimeOffset.UtcNow).Year;
        if (!await seed.BillingNumberCounters.AnyAsync(x => x.Year == year))
        {
            seed.BillingNumberCounters.Add(new() { Year = year, NextValue = 1000 });
            await seed.SaveChangesAsync();
        }

        var start = (await seed.BillingNumberCounters.AsNoTracking().SingleAsync(x => x.Year == year)).NextValue;
        var documents = new Documents(synchronize: true);
        await using var first = Context();
        await using var second = Context();
        var attempts = await Task.WhenAll(Issue(first, draft1.Id, documents), Issue(second, draft2.Id, documents));
        Assert.Single(attempts, x => x);
        seed.ChangeTracker.Clear();
        var drafts = await seed.Invoices.AsNoTracking().Where(x => x.Id == draft1.Id || x.Id == draft2.Id)
            .ToListAsync();
        var failed = Assert.Single(drafts, x => x.Status == InvoiceStatus.Draft);
        Assert.Null(failed.InvoiceNumber);
        await using var retry = Context();
        await Service(retry, new Documents()).IssueAsync(failed.Id, default);
        var numbers = await retry.Invoices.AsNoTracking().Where(x => x.Id == draft1.Id || x.Id == draft2.Id)
            .Select(x => x.InvoiceNumber).ToListAsync();
        Assert.Equal(2, numbers.Distinct().Count());
        Assert.DoesNotContain(numbers, string.IsNullOrWhiteSpace);
        Assert.Equal(start + 2,
            (await retry.BillingNumberCounters.AsNoTracking().SingleAsync(x => x.Year == year)).NextValue);
    }

    private static async Task<bool> Reserve(AppDbContext db, int workId)
    {
        try
        {
            await Service(db, new Documents()).DraftAsync(new([workId], 14, "RESERVATION"), default);
            return true;
        }
        catch (ConflictException)
        {
            return false;
        }
    }

    private static async Task<bool> Issue(AppDbContext db, int id, Documents documents)
    {
        try
        {
            await Service(db, documents).IssueAsync(id, default);
            return true;
        }
        catch (ConflictException)
        {
            return false;
        }
    }

    private static AppDbContext Context(IInterceptor? interceptor = null)
    {
        var connection = Environment.GetEnvironmentVariable("BILLING_TEST_POSTGRES") ??
                         throw new InvalidOperationException("Set BILLING_TEST_POSTGRES to a dedicated test database.");
        var parsed = new NpgsqlConnectionStringBuilder(connection);
        if (parsed.Database?.StartsWith("billing_test_", StringComparison.Ordinal) != true)
            throw new InvalidOperationException(
                "PostgreSQL billing tests require a dedicated database named billing_test_*.");
        var options =
            new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connection, pg => pg.EnableRetryOnFailure());
        if (interceptor is not null) options.AddInterceptors(interceptor);
        return new(options.Options);
    }

    private static BillingInvoiceService Service(AppDbContext db, IBillingDocumentIssuer documents) =>
        new(db, new BusinessTransaction(db), EmailSamples.Seller(), TimeProvider.System, documents);

    private static BillableWork Work() => new()
    {
        Client = new()
        {
            CompanyName = "Concurrency test", Street = "Test 1", PostalCode = "10115", City = "Berlin", Country = "DE"
        },
        Kind = BillableWorkKind.Manual, ServiceType = ServiceType.ItConsulting,
        Reference = $"concurrency:{Guid.NewGuid():N}",
        Description = "Approved concurrency test work", ServiceFrom = new(2026, 1, 1), ServiceTo = new(2026, 1, 1),
        Quantity = 1, Unit = PricingUnit.Hour, UnitPrice = 100, VatRate = .19m,
        TaxTreatment = TaxTreatment.StandardGermanVat, Status = BillableWorkStatus.Approved, PricingSnapshot = "{}"
    };

    private sealed class SaveBarrier : SaveChangesInterceptor
    {
        private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _arrivals;

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Interlocked.Increment(ref _arrivals) == 2) _ready.TrySetResult();
            await _ready.Task.WaitAsync(TimeSpan.FromSeconds(20), cancellationToken);
            return result;
        }
    }

    private sealed class Documents(bool synchronize = false) : IBillingDocumentIssuer
    {
        private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private int _arrivals;

        public async Task PrepareAsync(Invoice invoice, CancellationToken cancellationToken)
        {
            if (!synchronize) return;
            if (Interlocked.Increment(ref _arrivals) == 2) _ready.TrySetResult();
            await _ready.Task.WaitAsync(TimeSpan.FromSeconds(20), cancellationToken);
        }
    }
}

public sealed class PostgresBillingFactAttribute : FactAttribute
{
    public PostgresBillingFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BILLING_TEST_POSTGRES")))
            Skip =
                "Set BILLING_TEST_POSTGRES to a dedicated billing_test_* database for migration/concurrency verification.";
    }
}
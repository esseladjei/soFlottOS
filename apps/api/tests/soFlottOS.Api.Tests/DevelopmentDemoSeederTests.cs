using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Services;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class DevelopmentDemoSeederTests
{
    [Theory]
    [InlineData("Production", "Host=localhost;Database=soflott_db")]
    [InlineData("Staging", "Host=localhost;Database=soflott_db")]
    [InlineData("Development", "Host=database.example.com;Database=soflott_db")]
    [InlineData("Development", "Host=localhost,remote.example.com;Database=soflott_db")]
    [InlineData("Development", "Host=127.0.0.1;Database=production")]
    [InlineData("Development", "Host=/tmp;Database=soflott_db")]
    public void RefusesNonDevelopmentAndUnsafeDatabaseTargets(string environment, string target) =>
        Assert.Throws<InvalidOperationException>(() => DevelopmentDemoSeeder.ValidateTarget(environment, target));

    [Theory]
    [InlineData("Host=localhost;Database=soflott_db")]
    [InlineData("Host=127.0.0.1;Database=soflott_demo")]
    [InlineData("Host=::1;Database=billing_test_demo")]
    public void AllowsExplicitLocalDevelopmentTargets(string target) =>
        DevelopmentDemoSeeder.ValidateTarget("Development", target);

    [Fact]
    public async Task SeedsUsableScenariosAndRerunsWithoutReplacingExistingDataOrUserEdits()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var original = new User { Email = "existing@example.test", PasswordHash = "preserved", FullName = "Existing", Role = UserRole.Admin };
        db.Users.Add(original);
        db.BillingSettings.Add(new() { Version = 1, SnapshotJson = """{"companyName":"Existing issuer"}""" });
        (await db.BookingAvailability.SingleAsync()).IsBusy = true;
        await db.SaveChangesAsync();
        var seeder = Service(db);
        await seeder.SeedAsync("OnlyForTest123!");
        Assert.Equal(4, await db.Users.CountAsync());
        Assert.Equal(4, await db.Clients.CountAsync());
        Assert.Equal(2, await db.ExpressContracts.CountAsync());
        Assert.Equal(3, await db.DigitalContracts.CountAsync());
        Assert.Equal(6, await db.PricingProfiles.CountAsync());
        Assert.Equal(5, await db.Orders.CountAsync());
        Assert.Equal(7, await db.BillableWorks.CountAsync());
        Assert.Equal(1, await db.SelfBillingSettlements.CountAsync());
        Assert.Equal(6, await db.PricingAuditEntries.CountAsync());
        Assert.All(await db.PricingProfiles.ToListAsync(), x =>
        {
            Assert.False(x.IsDefault);
            Assert.NotNull(x.ClientId);
        });
        var route = await db.BillableWorks.SingleAsync(x => x.Reference == "DEV-DEMO-ROUTE-APPROVED");
        Assert.Equal(BillableWorkStatus.Approved, route.Status);
        var pricing = new BillingWorkService(db, TimeProvider.System);
        var row = (await pricing.ListAsync(default)).Single(x => x.Id == route.Id);
        Assert.Equal(143m, row.NetTotal);
        var draft = Assert.Single(await db.Invoices.Include(x => x.Lines).ToListAsync());
        Assert.True(draft.IsSharedBilling);
        Assert.Equal(InvoiceStatus.Draft, draft.Status);
        Assert.Null(draft.InvoiceNumber);
        Assert.Equal(180m, draft.NetTotal);
        Assert.Equal(214.20m, draft.GrossTotal);
        Assert.Single(draft.Lines);
        Assert.Empty(await db.BillingArtifacts.ToListAsync());
        Assert.Empty(await db.BillingNumberCounters.ToListAsync());
        Assert.Empty(await db.EmailMessages.ToListAsync());
        Assert.Empty(await db.NotificationMessages.ToListAsync());
        Assert.Empty(await db.BillingPayments.ToListAsync());
        Assert.Equal("preserved", original.PasswordHash);
        Assert.Equal(1, await db.BillingSettings.CountAsync());
        Assert.True((await db.BookingAvailability.SingleAsync()).IsBusy);

        route.Description = "User-edited route";
        var driver = await db.Users.SingleAsync(x => x.Role == UserRole.Driver);
        driver.Availability = DriverAvailability.Offline;
        await db.SaveChangesAsync();
        await seeder.SeedAsync("OnlyForTest123!");
        Assert.Equal(5, await db.Orders.CountAsync());
        Assert.Equal(7, await db.BillableWorks.CountAsync());
        Assert.Equal(1, await db.Invoices.CountAsync());
        Assert.Equal(6, await db.PricingAuditEntries.CountAsync());
        Assert.Equal("User-edited route", route.Description);
        Assert.Equal(DriverAvailability.Offline, driver.Availability);
        Assert.Equal(1, await db.BillingSettings.CountAsync());

        Assert.Equal(1, await pricing.SyncDeliveriesAsync(default));
        Assert.Equal(0, await pricing.SyncDeliveriesAsync(default));
        var captured = (await pricing.ListAsync(default)).Single(x => x.Kind == BillableWorkKind.Delivery);
        Assert.Equal(42m, captured.NetTotal);
        Assert.Equal(BillableWorkStatus.Pending, captured.Status);
    }

    [Fact]
    public async Task RefusesWeakOrChangedPasswordWithoutResettingAccounts()
    {
        using var database = new EmailTestDatabase();
        var seeder = Service(database.Context);
        await Assert.ThrowsAsync<ValidationException>(() => seeder.SeedAsync("weak"));
        Assert.Empty(await database.Context.Users.ToListAsync());
        await seeder.SeedAsync("OnlyForTest123!");
        await Assert.ThrowsAsync<ConflictException>(() => seeder.SeedAsync("DifferentTest123!"));
        Assert.Equal(3, await database.Context.Users.CountAsync());
        Assert.Equal(7, await database.Context.BillableWorks.CountAsync());
    }

    internal static DevelopmentDemoSeeder Service(AppDbContext db)
    {
        var clock = new FixedEmailClock(new(2026, 12, 3, 10, 0, 0, TimeSpan.Zero));
        var transaction = new BusinessTransaction(db);
        var work = new BillingWorkService(db, clock);
        var invoices = new BillingInvoiceService(db, transaction, EmailSamples.Seller(), clock, new NeverIssue());
        return new(db, new FakePasswordHasher(), work, invoices, transaction, clock, NullLogger<DevelopmentDemoSeeder>.Instance);
    }

    private sealed class NeverIssue : IBillingDocumentIssuer
    {
        public Task PrepareAsync(Invoice invoice, CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Demo seeding must not issue invoices.");
    }
}

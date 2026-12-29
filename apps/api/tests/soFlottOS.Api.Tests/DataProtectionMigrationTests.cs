using System.Net;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using soFlottOS.Api.Data;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class DataProtectionMigrationTests
{
    private const string PreviousMigration = "20261203182218_BillingFinancialConstraints";

    [PostgresBillingFact]
    public Task FreshDatabaseCanPersistAndReuseKeys() => WithSchema(async connectionString =>
    {
        await using (var context = Context(connectionString))
        {
            await context.Database.MigrateAsync();
            Assert.Empty(await context.Database.GetPendingMigrationsAsync());
        }

        string protectedValue;
        using (var services = Services(connectionString))
        {
            protectedValue = services.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("migration-test").Protect("test message");
        }
        using (var services = Services(connectionString))
        {
            var value = services.GetRequiredService<IDataProtectionProvider>()
                .CreateProtector("migration-test").Unprotect(protectedValue);
            Assert.Equal("test message", value);
        }

        await using var verify = Context(connectionString);
        Assert.NotEmpty(await verify.DataProtectionKeys.ToListAsync());
    });

    [PostgresBillingFact]
    public Task ExistingKeysSurviveMigrationAndRollback() => WithSchema(async connectionString =>
    {
        await using var context = Context(connectionString);
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "DataProtectionKeys" (
                "Id" serial PRIMARY KEY, "FriendlyName" text, "Xml" text
            );
            INSERT INTO "DataProtectionKeys" ("FriendlyName", "Xml") VALUES ('existing', '<key />');
            """);

        await context.Database.MigrateAsync();
        var existing = await context.DataProtectionKeys.SingleAsync();
        Assert.Equal("existing", existing.FriendlyName);
        Assert.Equal("<key />", existing.Xml);

        var migrator = context.GetService<IMigrator>();
        await migrator.MigrateAsync(PreviousMigration);
        await migrator.MigrateAsync();
        context.DataProtectionKeys.Add(new DataProtectionKey { FriendlyName = "new", Xml = "<key />" });
        await context.SaveChangesAsync();
        Assert.Equal(2, await context.DataProtectionKeys.CountAsync());
    });

    [PostgresBillingFact]
    public Task GeneratedIdempotentScriptCanBeAppliedTwice() => WithSchema(async connectionString =>
    {
        await using var context = Context(connectionString);
        var script = context.GetService<IMigrator>().GenerateScript(options: MigrationsSqlGenerationOptions.Idempotent);
        await context.Database.ExecuteSqlRawAsync(script);
        await context.Database.ExecuteSqlRawAsync(script);
        context.DataProtectionKeys.Add(new DataProtectionKey { FriendlyName = "new", Xml = "<key />" });
        await context.SaveChangesAsync();
        Assert.Equal(1, await context.DataProtectionKeys.CountAsync());
    });

    [PostgresBillingFact]
    public Task IncompatibleExistingTableStopsMigrationWithoutChangingIt() => WithSchema(async connectionString =>
    {
        await using var context = Context(connectionString);
        await context.Database.ExecuteSqlRawAsync("""
            CREATE TABLE "DataProtectionKeys" ("Id" integer, "Xml" text);
            INSERT INTO "DataProtectionKeys" ("Id", "Xml") VALUES (42, '<key />');
            """);

        var error = await Assert.ThrowsAsync<PostgresException>(() => context.Database.MigrateAsync());
        Assert.Contains("Existing DataProtectionKeys table is incompatible", error.MessageText);
        Assert.Equal(1, await context.Database.SqlQueryRaw<int>(
            """SELECT count(*)::integer AS "Value" FROM "DataProtectionKeys" WHERE "Id" = 42""").SingleAsync());
    });

    private static AppDbContext Context(string connectionString) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options);

    private static ServiceProvider Services(string connectionString)
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));
        services.AddDataProtection().SetApplicationName("migration-test").PersistKeysToDbContext<AppDbContext>();
        return services.BuildServiceProvider();
    }

    private static async Task WithSchema(Func<string, Task> test)
    {
        var connectionString = Environment.GetEnvironmentVariable("BILLING_TEST_POSTGRES")
            ?? throw new InvalidOperationException("Set BILLING_TEST_POSTGRES to a disposable local test database.");
        var builder = new NpgsqlConnectionStringBuilder(connectionString) { Pooling = false };
        if (builder.Database?.StartsWith("billing_test_", StringComparison.Ordinal) != true ||
            builder.Host is not { } host ||
            !(host.Equals("localhost", StringComparison.OrdinalIgnoreCase) ||
              IPAddress.TryParse(host, out var address) && IPAddress.IsLoopback(address)))
            throw new InvalidOperationException("Migration tests require a local billing_test_* database.");

        await using var admin = new NpgsqlConnection(builder.ConnectionString);
        await admin.OpenAsync();
        var schema = $"migration_test_{Guid.NewGuid():N}";
        await using (var create = new NpgsqlCommand($"""CREATE SCHEMA "{schema}" """, admin))
            await create.ExecuteNonQueryAsync();
        try
        {
            builder.SearchPath = schema;
            await test(builder.ConnectionString);
        }
        finally
        {
            await using var drop = new NpgsqlCommand($"""DROP SCHEMA "{schema}" CASCADE""", admin);
            await drop.ExecuteNonQueryAsync();
        }
    }
}

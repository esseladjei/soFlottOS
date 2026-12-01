using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using soFlottOS.Api.Data;
using soFlottOS.Api.Data.Migrations;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class BillingMetadataMigrationTests
{
    [Fact]
    public void LegacyOrdersAndInvoices_GetValidMetadataAndInvoiceVatRates()
    {
        SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_sqlite3());
        using var connection = new SqliteConnection("Data Source=:memory:");
        connection.Open();
        using var context = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        context.Database.ExecuteSqlRaw("""
            CREATE TABLE "Orders" ("Id" INTEGER PRIMARY KEY);
            CREATE TABLE "Invoices" ("Id" INTEGER PRIMARY KEY, "OrderId" INTEGER NOT NULL UNIQUE, "VatRate" NUMERIC NOT NULL);
            INSERT INTO "Orders" ("Id") VALUES (1), (2), (3), (4);
            INSERT INTO "Invoices" ("Id", "OrderId", "VatRate") VALUES (11, 1, 0.19), (12, 2, 0.07), (13, 3, 0);
            """);

        var operations = new AddCostAndPricingEngine().UpOperations
            .Where(op => op is AddColumnOperation { Table: "Orders" or "Invoices" } || op is SqlOperation)
            .ToList();
        var commands = context.GetService<IMigrationsSqlGenerator>().Generate(operations);
        foreach (var command in commands)
        {
            context.Database.ExecuteSqlRaw(command.CommandText);
        }

        using var query = connection.CreateCommand();
        query.CommandText = """
            SELECT o."ServiceType", o."TaxTreatment", o."VatRate",
                   i."ServiceType", i."TaxTreatment", i."VatRate"
            FROM "Orders" o LEFT JOIN "Invoices" i ON i."OrderId" = o."Id"
            ORDER BY o."Id";
            """;
        using var reader = query.ExecuteReader();
        foreach (var expectedRate in new[] { 0.19m, 0.07m, 0m, 0.19m })
        {
            Assert.True(reader.Read());
            Assert.Equal("OnDemandDelivery", reader.GetString(0));
            Assert.Equal("StandardGermanVat", reader.GetString(1));
            Assert.Equal(expectedRate, reader.GetDecimal(2));
            if (!reader.IsDBNull(3))
            {
                Assert.Equal("OnDemandDelivery", reader.GetString(3));
                Assert.Equal("StandardGermanVat", reader.GetString(4));
                Assert.Equal(expectedRate, reader.GetDecimal(5));
            }
        }
        Assert.False(reader.Read());
    }
}

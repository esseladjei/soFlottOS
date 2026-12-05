using System.Text;
using System.Xml.Linq;
using Microsoft.Extensions.Logging.Abstractions;
using soFlottOS.Api.Common;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities.Pricing;
using soFlottOS.Api.Services;
using soFlottOS.Api.Services.BillingDocuments;
using soFlottOS.Api.Services.Pricing;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class BillingDocumentTests
{
    internal static InvoiceDocumentData Sample(TaxTreatment treatment = TaxTreatment.StandardGermanVat) =>
        new("SOFLOTT-2026-1000", new(2026, 12, 3), new(2026, 12, 17), "EUR",
            new("soFlott UG (haftungsbeschränkt)", "Musterstraße 1", "Berlin", "10115", "DE",
                "rechnung@example.com", "+49 30 1234567", "DE123456789", null, "HRB 12345", "Amtsgericht Berlin",
                "Max Muster"),
            new("Example Customer Ltd", "Example Street 2",
                treatment == TaxTreatment.ReverseChargeEu ? "Dublin" : "Berlin",
                "10115",
                treatment == TaxTreatment.ReverseChargeEu ? "IE" :
                treatment == TaxTreatment.NonTaxableThirdCountry ? "GB" : "DE",
                "accounts@example.com", VatId: treatment == TaxTreatment.ReverseChargeEu ? "IE6388047V" : null),
            "PO-123", "DE89370400440532013000", "COBADEFFXXX",
            [
                new("API integration: accepted shipment status endpoint, milestone API-01", 2m, "Hour", 100m, 200m,
                    treatment == TaxTreatment.StandardGermanVat ? 0.19m : 0m, treatment, new(2026, 12, 1),
                    new(2026, 12, 2))
            ]);

    [Fact]
    public void StructuredInvoiceContainsServiceEvidenceAndConsistentTotals()
    {
        var data = Sample() with
        {
            Lines =
            [
                new("Approved engineering time", 3m, "Hour", 33.3333m, 100m, 0.19m, TaxTreatment.StandardGermanVat,
                    new(2026, 12, 1), new(2026, 12, 2)),
                new("Accepted milestone", 1m, "Project", 10m, 10m, 0.19m, TaxTreatment.StandardGermanVat,
                    new(2026, 12, 2), new(2026, 12, 2))
            ]
        };
        using var stream = new MemoryStream(CiiInvoiceWriter.Write(data, true));
        var xml = XDocument.Load(stream);
        XNamespace ram = "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100";
        Assert.Contains(CiiInvoiceWriter.XRechnungProfile, xml.ToString());
        Assert.Equal(2, xml.Descendants(ram + "IncludedSupplyChainTradeLineItem").Count());
        Assert.Equal("130.90", xml.Descendants(ram + "GrandTotalAmount").Single().Value);
        Assert.Equal("20.90", xml.Descendants(ram + "TaxTotalAmount").Single().Value);
        Assert.Contains("Approved engineering time", xml.ToString());
        Assert.Contains("HUR", xml.ToString());
        Assert.Contains("20261201", xml.ToString());
        Assert.DoesNotContain("CostProfile", xml.ToString());
    }

    [Theory]
    [InlineData(TaxTreatment.ReverseChargeEu, "AE")]
    [InlineData(TaxTreatment.NonTaxableThirdCountry, "O")]
    public void ZeroVatCategoriesAreNotMisrepresentedAsStandardZeroRate(TaxTreatment treatment, string category)
    {
        var xml = Encoding.UTF8.GetString(CiiInvoiceWriter.Write(Sample(treatment), false));
        Assert.Contains($"<ram:CategoryCode>{category}</ram:CategoryCode>", xml);
        Assert.Contains("<ram:ExemptionReason>", xml);
        Assert.Contains("<ram:GrandTotalAmount>200.00</ram:GrandTotalAmount>", xml);
    }

    [Fact]
    public void CreditReferencesOriginalInvoiceWithPositiveCreditAmounts()
    {
        var xml = Encoding.UTF8.GetString(CiiInvoiceWriter.Write(Sample() with
        {
            Number = "SOFLOTT-2026-1001", CorrectionOf = "SOFLOTT-2026-1000",
            CorrectionReason = "Agreed full cancellation"
        }, true));
        Assert.Contains("<ram:TypeCode>381</ram:TypeCode>", xml);
        Assert.Contains("<ram:IssuerAssignedID>SOFLOTT-2026-1000</ram:IssuerAssignedID>", xml);
        Assert.Contains("<ram:GrandTotalAmount>238.00</ram:GrandTotalAmount>", xml);
    }

    [Fact]
    public void OutsideVatScopeOmitsVatIdentifiersButPreservesLegalIdentity()
    {
        var xml = Encoding.UTF8.GetString(CiiInvoiceWriter.Write(Sample(TaxTreatment.NonTaxableThirdCountry), true));
        Assert.DoesNotContain("schemeID=\"VA\"", xml);
        Assert.Contains("HRB 12345", xml);
        Assert.Contains("<ram:RateApplicablePercent>0.00</ram:RateApplicablePercent>", xml);
    }

    [Fact]
    public void CustomerDescriptionsAreEncodedInBothRepresentations()
    {
        var data = Sample() with
        {
            Lines = [Sample().Lines[0] with { Description = "Maintenance <script> & support" }]
        };
        var xml = Encoding.UTF8.GetString(CiiInvoiceWriter.Write(data, true));
        var fo = InvoiceFoWriter.Write(data).ToString();
        Assert.Contains("Maintenance &lt;script&gt; &amp; support", xml);
        Assert.Contains("Maintenance &lt;script&gt; &amp; support", fo);
    }

    [Fact]
    public void AgreedUnitPricePrecisionIsNotRoundedAwayInEitherRepresentation()
    {
        var data = Sample() with
        {
            Lines = [Sample().Lines[0] with { Quantity = 10000, UnitPrice = 1.1234567m, NetTotal = 11234.57m }]
        };
        Assert.Contains("<ram:ChargeAmount>1.1234567</ram:ChargeAmount>",
            Encoding.UTF8.GetString(CiiInvoiceWriter.Write(data, true)));
        Assert.Contains("1,1234567", InvoiceFoWriter.Write(data).ToString());
    }

    [Theory]
    [InlineData("<validation><summary status=\"invalid\"/></validation>")]
    [InlineData("<validation><xml><summary status=\"valid\"/></xml></validation>")]
    [InlineData(
        "<validation><pdf><validationReport isCompliant=\"false\"/></pdf><summary status=\"valid\"/></validation>")]
    public void ValidationRequiresExplicitOverallSuccessAndPdfConformance(string report) =>
        Assert.Throws<ConflictException>(() => MustangDocumentEngine.RequireValidReport(report));

    [Fact]
    public void MissingReportCannotBeTreatedAsValidationSuccess() =>
        Assert.Throws<InvalidOperationException>(() => MustangDocumentEngine.RequireValidReport("Completed"));

    [Fact]
    public void ValidReportIsAccepted() =>
        MustangDocumentEngine.RequireValidReport(
            "<?xml version=\"1.0\"?><validation><summary status=\"valid\"/></validation>");

    [Fact]
    public async Task MissingDocumentRuntimeBlocksIssuance()
    {
        var engine = new MustangDocumentEngine(new() { MustangJarPath = "/missing/validator.jar" },
            NullLogger<MustangDocumentEngine>.Instance);
        await Assert.ThrowsAsync<ConflictException>(() => engine.GenerateAsync(Sample(), default));
    }

    [DocumentEngineFact]
    public async Task RealValidatorAcceptsXRechnungAndHybridPdfForAllSupportedTaxTreatments()
    {
        var fixtureDirectory = Environment.GetEnvironmentVariable("BILLING_TEST_ARTIFACTS");
        if (!string.IsNullOrWhiteSpace(fixtureDirectory))
        {
            Directory.CreateDirectory(fixtureDirectory);
            await File.WriteAllBytesAsync(Path.Combine(fixtureDirectory, "sample.xml"),
                CiiInvoiceWriter.Write(Sample(), false));
        }

        var engine = new MustangDocumentEngine(new()
        {
            JavaPath = Environment.GetEnvironmentVariable("BILLING_TEST_JAVA") ?? "java",
            MustangJarPath = Environment.GetEnvironmentVariable("BILLING_TEST_MUSTANG")!,
            TimeoutSeconds = 120
        }, NullLogger<MustangDocumentEngine>.Instance);
        foreach (var treatment in Enum.GetValues<TaxTreatment>())
        {
            var result = await engine.GenerateAsync(Sample(treatment), default);
            Assert.StartsWith("%PDF-", Encoding.ASCII.GetString(result.Pdf.AsSpan(0, 5)));
            Assert.Contains("status=\"valid\"", result.XmlReport);
            Assert.Contains("<summary status=\"valid\"/>", result.PdfReport);
            Assert.DoesNotContain("status=\"invalid\"", result.PdfReport);
            if (!string.IsNullOrWhiteSpace(fixtureDirectory))
            {
                await File.WriteAllBytesAsync(Path.Combine(fixtureDirectory, $"{treatment}.pdf"), result.Pdf);
                await File.WriteAllBytesAsync(Path.Combine(fixtureDirectory, $"{treatment}.xml"), result.Xml);
                await File.WriteAllTextAsync(Path.Combine(fixtureDirectory, $"{treatment}-report.xml"),
                    result.PdfReport);
            }
        }

        var credit = await engine.GenerateAsync(Sample() with
        {
            Number = "SOFLOTT-2026-1001", CorrectionOf = "SOFLOTT-2026-1000",
            CorrectionReason = "Full service cancellation"
        }, default);
        Assert.Contains("status=\"valid\"", credit.PdfReport);
        var manyLines = Sample() with
        {
            Lines = Enumerable.Range(1, 80).Select(i => Sample().Lines[0] with
            {
                Description =
                $"Accepted maintenance service {i}: shipment interface & monitoring, approved engineering hours"
            }).ToArray()
        };
        var multiplePages = await engine.GenerateAsync(manyLines, default);
        Assert.Contains("status=\"valid\"", multiplePages.PdfReport);
        Assert.True(multiplePages.Pdf.Length > credit.Pdf.Length);
        if (!string.IsNullOrWhiteSpace(fixtureDirectory))
            await File.WriteAllBytesAsync(Path.Combine(fixtureDirectory, "multiple-pages.pdf"), multiplePages.Pdf);
        var precision = await engine.GenerateAsync(Sample() with
        {
            Lines =
            [
                Sample().Lines[0] with { Quantity = 10000m, UnitPrice = 1.1234567m, NetTotal = 11234.57m },
                Sample().Lines[0] with { Description = "Agreed discount", Quantity = -1m, UnitPrice = 10m, NetTotal = -10m }
            ]
        }, default);
        Assert.Contains("status=\"valid\"", precision.PdfReport);
        var profile = new PricingProfile { Strategy = PricingStrategyType.RateCard, MinimumPrice = 30m };
        profile.Rates.Add(new() { Label = "Base fee", Unit = PricingUnit.Fixed, Rate = 10m });
        profile.Rates.Add(new() { Label = "Distance", Unit = PricingUnit.Kilometre, Rate = 2m, IncludedQuantity = 3m, SortOrder = 1 });
        profile.Rates.Add(new() { Label = "Stops", Unit = PricingUnit.Stop, Rate = 1.255m, SortOrder = 2 });
        var quantities = new PricingQuantities(Kilometres: 5m, Stops: 2m);
        var calculated = PricingCalculator.Calculate(new(ServiceType.ContractedRoute, 1, quantities), profile,
            TaxTreatment.StandardGermanVat, .19m, new(2026, 12, 1));
        var sellingLines = BillingSellingPrices.FromCalculation(calculated, profile, quantities);
        Assert.Equal(4, sellingLines.Count);
        var itemized = await engine.GenerateAsync(Sample() with
        {
            Lines = sellingLines.Select(line => Sample().Lines[0] with
            {
                Description = line.Description, Quantity = line.Quantity, Unit = line.Unit.ToString(),
                UnitPrice = line.UnitPrice, NetTotal = line.NetTotal
            }).ToArray()
        }, default);
        Assert.Contains("status=\"valid\"", itemized.PdfReport);
    }
}

public sealed class DocumentEngineFactAttribute : FactAttribute
{
    public DocumentEngineFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("BILLING_TEST_MUSTANG")))
            Skip = "Set BILLING_TEST_MUSTANG and BILLING_TEST_JAVA to run the real local XML/PDF-A validation.";
    }
}
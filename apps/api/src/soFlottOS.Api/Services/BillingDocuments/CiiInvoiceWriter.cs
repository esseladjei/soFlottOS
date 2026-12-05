using System.Globalization;
using System.Text;
using System.Xml.Linq;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Services.Pricing;

namespace soFlottOS.Api.Services.BillingDocuments;

public sealed record DocumentParty(
    string Name,
    string Street,
    string City,
    string PostalCode,
    string CountryCode,
    string Email,
    string? Phone = null,
    string? VatId = null,
    string? TaxNumber = null,
    string? RegistrationNumber = null,
    string? RegistrationCourt = null,
    string? ManagingDirector = null);

public sealed record DocumentLine(
    string Description,
    decimal Quantity,
    string Unit,
    decimal UnitPrice,
    decimal NetTotal,
    decimal VatRate,
    TaxTreatment TaxTreatment,
    DateOnly ServiceFrom,
    DateOnly ServiceTo);

public sealed record InvoiceDocumentData(
    string Number,
    DateOnly IssueDate,
    DateOnly DueDate,
    string Currency,
    DocumentParty Seller,
    DocumentParty Buyer,
    string BuyerReference,
    string Iban,
    string? Bic,
    IReadOnlyList<DocumentLine> Lines,
    string? CorrectionOf = null,
    string? CorrectionReason = null);

/// <summary>One monetary and service model for the structured invoice and its PDF visualization.</summary>
public static class CiiInvoiceWriter
{
    public const string XRechnungProfile = "urn:cen.eu:en16931:2017#compliant#urn:xeinkauf.de:kosit:xrechnung_3.0";
    public const string FacturXProfile = "urn:cen.eu:en16931:2017";
    private static readonly XNamespace Rsm = "urn:un:unece:uncefact:data:standard:CrossIndustryInvoice:100";

    private static readonly XNamespace Ram =
        "urn:un:unece:uncefact:data:standard:ReusableAggregateBusinessInformationEntity:100";

    private static readonly XNamespace Udt = "urn:un:unece:uncefact:data:standard:UnqualifiedDataType:100";

    public static byte[] Write(InvoiceDocumentData invoice, bool xRechnung)
    {
        if (invoice.Lines.Count == 0)
            throw new InvalidOperationException("An invoice document requires at least one service line.");
        var groups = invoice.Lines.GroupBy(l => (l.TaxTreatment, l.VatRate)).ToArray();
        var net = invoice.Lines.Sum(l => l.NetTotal);
        var vat = groups.Sum(g => Money(g.Sum(l => l.NetTotal) * g.Key.VatRate));
        var root = new XElement(Rsm + "CrossIndustryInvoice",
            new XAttribute(XNamespace.Xmlns + "rsm", Rsm),
            new XAttribute(XNamespace.Xmlns + "ram", Ram),
            new XAttribute(XNamespace.Xmlns + "udt", Udt),
            new XElement(Rsm + "ExchangedDocumentContext",
                E("BusinessProcessSpecifiedDocumentContextParameter",
                    E("ID", "urn:fdc:peppol.eu:2017:poacc:billing:01:1.0")),
                E("GuidelineSpecifiedDocumentContextParameter",
                    E("ID", xRechnung ? XRechnungProfile : FacturXProfile))),
            new XElement(Rsm + "ExchangedDocument",
                E("ID", invoice.Number), E("TypeCode", invoice.CorrectionOf is null ? "380" : "381"),
                Date("IssueDateTime", invoice.IssueDate),
                string.IsNullOrWhiteSpace(invoice.CorrectionReason)
                    ? null
                    : E("IncludedNote", E("Content", invoice.CorrectionReason)),
                E("IncludedNote", E("Content", SellerDisclosure(invoice.Seller)))),
            new XElement(Rsm + "SupplyChainTradeTransaction",
                invoice.Lines.Select((line, index) => Line(line, index + 1)),
                E("ApplicableHeaderTradeAgreement",
                    E("BuyerReference", invoice.BuyerReference),
                    Party("SellerTradeParty", invoice.Seller, true,
                        groups.Any(g => g.Key.TaxTreatment == TaxTreatment.NonTaxableThirdCountry)),
                    Party("BuyerTradeParty", invoice.Buyer, false,
                        groups.Any(g => g.Key.TaxTreatment == TaxTreatment.NonTaxableThirdCountry))),
                E("ApplicableHeaderTradeDelivery",
                    E("ActualDeliverySupplyChainEvent",
                        Date("OccurrenceDateTime", invoice.Lines.Max(l => l.ServiceTo)))),
                E("ApplicableHeaderTradeSettlement",
                    E("PaymentReference", invoice.Number),
                    E("InvoiceCurrencyCode", invoice.Currency),
                    E("SpecifiedTradeSettlementPaymentMeans",
                        E("TypeCode", "58"),
                        E("Information", "SEPA credit transfer"),
                        E("PayeePartyCreditorFinancialAccount", E("IBANID", invoice.Iban.Replace(" ", "")),
                            E("AccountName", invoice.Seller.Name)),
                        string.IsNullOrWhiteSpace(invoice.Bic)
                            ? null
                            : E("PayeeSpecifiedCreditorFinancialInstitution", E("BICID", invoice.Bic))),
                    groups.Select(g => HeaderTax(g.Key.TaxTreatment, g.Key.VatRate, g.Sum(l => l.NetTotal))),
                    E("BillingSpecifiedPeriod",
                        Date("StartDateTime", invoice.Lines.Min(l => l.ServiceFrom)),
                        Date("EndDateTime", invoice.Lines.Max(l => l.ServiceTo))),
                    E("SpecifiedTradePaymentTerms",
                        E("Description", $"Payment reference: {invoice.Number}"),
                        Date("DueDateDateTime", invoice.DueDate)),
                    E("SpecifiedTradeSettlementHeaderMonetarySummation",
                        Amount("LineTotalAmount", net), Amount("ChargeTotalAmount", 0),
                        Amount("AllowanceTotalAmount", 0),
                        Amount("TaxBasisTotalAmount", net),
                        E("TaxTotalAmount", new XAttribute("currencyID", invoice.Currency), Decimal(vat)),
                        Amount("GrandTotalAmount", net + vat), Amount("DuePayableAmount", net + vat)),
                    invoice.CorrectionOf is null
                        ? null
                        : E("InvoiceReferencedDocument", E("IssuerAssignedID", invoice.CorrectionOf)))));
        using var stream = new MemoryStream();
        new XDocument(new XDeclaration("1.0", "utf-8", null), root).Save(stream);
        return stream.ToArray();
    }

    private static XElement Line(DocumentLine line, int index) =>
        E("IncludedSupplyChainTradeLineItem",
            E("AssociatedDocumentLineDocument", E("LineID", index)),
            E("SpecifiedTradeProduct", E("Name", line.Description)),
            E("SpecifiedLineTradeAgreement", E("NetPriceProductTradePrice",
                E("ChargeAmount", line.UnitPrice.ToString("0.############################", CultureInfo.InvariantCulture)))),
            E("SpecifiedLineTradeDelivery", E("BilledQuantity", new XAttribute("unitCode", UnitCode(line.Unit)),
                line.Quantity.ToString("0.####", CultureInfo.InvariantCulture))),
            E("SpecifiedLineTradeSettlement",
                E("ApplicableTradeTax", E("TypeCode", "VAT"), E("CategoryCode", Category(line.TaxTreatment)),
                    line.TaxTreatment == TaxTreatment.NonTaxableThirdCountry
                        ? null
                        : E("RateApplicablePercent", Decimal(line.VatRate * 100))),
                E("BillingSpecifiedPeriod", Date("StartDateTime", line.ServiceFrom),
                    Date("EndDateTime", line.ServiceTo)),
                E("SpecifiedTradeSettlementLineMonetarySummation", Amount("LineTotalAmount", line.NetTotal))));

    private static XElement HeaderTax(TaxTreatment treatment, decimal rate, decimal basis) =>
        E("ApplicableTradeTax", Amount("CalculatedAmount", Money(basis * rate)), E("TypeCode", "VAT"),
            treatment == TaxTreatment.StandardGermanVat
                ? null
                : E("ExemptionReason", TaxTreatmentResolver.NoteFor(treatment)),
            Amount("BasisAmount", basis), E("CategoryCode", Category(treatment)),
            E("RateApplicablePercent", Decimal(rate * 100)));

    private static XElement Party(string element, DocumentParty party, bool seller, bool outsideVatScope) =>
        E(element, E("Name", party.Name),
            !seller || string.IsNullOrWhiteSpace(party.RegistrationNumber)
                ? null
                : E("SpecifiedLegalOrganization", E("ID", party.RegistrationNumber)),
            !seller
                ? null
                : E("DefinedTradeContact",
                    E("PersonName",
                        string.IsNullOrWhiteSpace(party.ManagingDirector) ? party.Name : party.ManagingDirector),
                    E("TelephoneUniversalCommunication", E("CompleteNumber", party.Phone)),
                    E("EmailURIUniversalCommunication", E("URIID", party.Email))),
            E("PostalTradeAddress", E("PostcodeCode", party.PostalCode), E("LineOne", party.Street),
                E("CityName", party.City), E("CountryID", party.CountryCode)),
            string.IsNullOrWhiteSpace(party.Email)
                ? null
                : E("URIUniversalCommunication", E("URIID", new XAttribute("schemeID", "EM"), party.Email)),
            outsideVatScope || string.IsNullOrWhiteSpace(party.VatId)
                ? null
                : E("SpecifiedTaxRegistration", E("ID", new XAttribute("schemeID", "VA"), party.VatId)),
            !seller || string.IsNullOrWhiteSpace(party.TaxNumber)
                ? null
                : E("SpecifiedTaxRegistration", E("ID", new XAttribute("schemeID", "FC"), party.TaxNumber)));

    public static string UnitCode(string unit) => unit switch
    {
        "Kilometre" => "KMT", "Hour" => "HUR", "Day" => "DAY", "Month" => "MON",
        "Delivery" or "Stop" or "Parcel" or "Route" or "Project" or "Fixed" => "C62",
        _ => throw new InvalidOperationException($"Unsupported invoice unit '{unit}'.")
    };

    private static string Category(TaxTreatment treatment) => treatment switch
    {
        TaxTreatment.StandardGermanVat => "S",
        TaxTreatment.ReverseChargeEu => "AE",
        TaxTreatment.NonTaxableThirdCountry => "O",
        _ => throw new InvalidOperationException("Unsupported VAT treatment.")
    };

    private static string SellerDisclosure(DocumentParty party) =>
        string.Join("; ", new[]
            {
                party.Name, party.RegistrationCourt, party.RegistrationNumber,
                string.IsNullOrWhiteSpace(party.ManagingDirector) ? null : $"Geschäftsführung: {party.ManagingDirector}"
            }
            .Where(s => !string.IsNullOrWhiteSpace(s)));

    private static XElement E(string name, params object?[] values) => new(Ram + name, values);

    private static XElement Date(string name, DateOnly date) =>
        E(name,
            new XElement(Udt + "DateTimeString", new XAttribute("format", "102"),
                date.ToString("yyyyMMdd", CultureInfo.InvariantCulture)));

    private static XElement Amount(string name, decimal amount) => E(name, Decimal(amount));
    private static string Decimal(decimal amount) => amount.ToString("0.00", CultureInfo.InvariantCulture);
    private static decimal Money(decimal amount) => decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
}
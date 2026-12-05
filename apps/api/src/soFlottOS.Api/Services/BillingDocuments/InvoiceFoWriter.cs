using System.Globalization;
using System.Xml.Linq;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Services.Pricing;

namespace soFlottOS.Api.Services.BillingDocuments;

/// <summary>Print-first A4 layout, built from the same immutable data as both XML profiles.</summary>
internal static class InvoiceFoWriter
{
    private static readonly XNamespace Fo = "http://www.w3.org/1999/XSL/Format";
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("de-DE");

    internal static XDocument Write(InvoiceDocumentData invoice)
    {
        var groups = invoice.Lines.GroupBy(l => (l.TaxTreatment, l.VatRate)).ToArray();
        var net = invoice.Lines.Sum(l => l.NetTotal);
        var vat = groups.Sum(g =>
            decimal.Round(g.Sum(l => l.NetTotal) * g.Key.VatRate, 2, MidpointRounding.AwayFromZero));
        var outsideVatScope = groups.Any(g => g.Key.TaxTreatment == TaxTreatment.NonTaxableThirdCountry);
        return new XDocument(
            F("root", A("font-family", "InvoiceSans"), A("font-size", "10pt"), A("color", "#1c1917"),
                F("layout-master-set",
                    F("simple-page-master", A("master-name", "invoice"), A("page-height", "297mm"),
                        A("page-width", "210mm"),
                        A("margin", "20mm"),
                        F("region-body", A("margin-bottom", "25mm")),
                        F("region-after", A("extent", "20mm")))),
                F("page-sequence", A("master-reference", "invoice"),
                    F("static-content", A("flow-name", "xsl-region-after"),
                        F("block", A("border-top", "0.5pt solid #d6d3d1"), A("padding-top", "3mm"),
                            A("font-size", "8pt"), A("color", "#57534e"),
                            $"{invoice.Seller.Name} | {invoice.Seller.Email} | {invoice.Seller.Phone}"),
                        F("block", A("font-size", "8pt"), A("color", "#57534e"),
                            string.Join(" | ", new[]
                                {
                                    invoice.Seller.RegistrationCourt, invoice.Seller.RegistrationNumber,
                                    string.IsNullOrWhiteSpace(invoice.Seller.ManagingDirector)
                                        ? null
                                        : $"Geschäftsführung: {invoice.Seller.ManagingDirector}"
                                }
                                .Where(s => !string.IsNullOrWhiteSpace(s)))),
                        F("block", A("font-size", "8pt"), A("color", "#57534e"),
                            $"Steuernummer: {invoice.Seller.TaxNumber ?? "—"}" +
                            (outsideVatScope ? "" : $" | USt-IdNr.: {invoice.Seller.VatId ?? "—"}")),
                        F("block", A("font-size", "8pt"), A("text-align", "right"), "Seite ", F("page-number"))),
                    F("flow", A("flow-name", "xsl-region-body"),
                        F("block", A("font-size", "28pt"), A("font-weight", "bold"), A("color", "#ea580c"),
                            A("border-bottom", "2pt solid #ea580c"), A("padding-bottom", "5mm"),
                            A("space-after", "10mm"), "soFlott"),
                        F("block", A("font-size", "8pt"), A("color", "#57534e"), A("space-after", "3mm"),
                            $"{invoice.Seller.Name}, {invoice.Seller.Street}, {invoice.Seller.PostalCode} {invoice.Seller.City}"),
                        F("block", A("font-weight", "bold"), invoice.Buyer.Name),
                        Block(invoice.Buyer.Street),
                        Block($"{invoice.Buyer.PostalCode} {invoice.Buyer.City}"),
                        Block(invoice.Buyer.CountryCode),
                        outsideVatScope || string.IsNullOrWhiteSpace(invoice.Buyer.VatId)
                            ? null
                            : Block($"USt-IdNr.: {invoice.Buyer.VatId}"),
                        F("block", A("font-size", "22pt"), A("font-weight", "bold"), A("space-before", "12mm"),
                            invoice.CorrectionOf is null ? "Rechnung" : "Rechnungskorrektur"),
                        F("block", A("font-size", "12pt"), A("space-after", "5mm"), invoice.Number),
                        Block($"Rechnungsdatum: {Date(invoice.IssueDate)}    Fällig am: {Date(invoice.DueDate)}"),
                        Block($"Ihre Referenz: {invoice.BuyerReference}    Währung: {invoice.Currency}"),
                        invoice.CorrectionOf is null ? null : Block($"Bezug auf Rechnung: {invoice.CorrectionOf}"),
                        string.IsNullOrWhiteSpace(invoice.CorrectionReason) ? null : Block(invoice.CorrectionReason),
                        F("table", A("table-layout", "fixed"), A("width", "170mm"), A("space-before", "7mm"),
                            new[] { "80mm", "16mm", "26mm", "18mm", "30mm" }.Select(w =>
                                F("table-column", A("column-width", w))),
                            F("table-header", F("table-row", A("background-color", "#f5f5f4"),
                                Cell("Leistung", true), Cell("Menge", true, true), Cell("Einzelpreis", true, true),
                                Cell("USt.", true, true), Cell("Netto", true, true))),
                            F("table-body", invoice.Lines.Select(line =>
                                F("table-row", A("keep-together.within-page", "always"),
                                    F("table-cell", A("padding", "3mm 2mm"), A("border-bottom", "0.5pt solid #e7e5e4"),
                                        Block(line.Description),
                                        F("block", A("font-size", "8pt"), A("color", "#57534e"),
                                            $"Leistungszeitraum: {Date(line.ServiceFrom)} – {Date(line.ServiceTo)}")),
                                    Cell($"{line.Quantity.ToString("0.####", Culture)} {Unit(line.Unit)}", right: true),
                                    Cell(line.UnitPrice.ToString("#,##0.00##########################", Culture), right: true),
                                    Cell($"{(line.VatRate * 100).ToString("0.##", Culture)} %", right: true),
                                    Cell(Money(line.NetTotal), right: true))))),
                        F("block", A("space-before", "6mm"), A("text-align", "right"),
                            $"Nettobetrag: {Money(net)} {invoice.Currency}"),
                        groups.Select(g => F("block", A("text-align", "right"),
                            $"Umsatzsteuer {(g.Key.VatRate * 100).ToString("0.##", Culture)} % auf {Money(g.Sum(l => l.NetTotal))}: " +
                            $"{Money(decimal.Round(g.Sum(l => l.NetTotal) * g.Key.VatRate, 2, MidpointRounding.AwayFromZero))} {invoice.Currency}")),
                        F("block", A("text-align", "right"), A("font-size", "14pt"), A("font-weight", "bold"),
                            A("space-before", "3mm"), $"Gesamtbetrag: {Money(net + vat)} {invoice.Currency}"),
                        groups.Where(g => g.Key.TaxTreatment != TaxTreatment.StandardGermanVat)
                            .Select(g => F("block", A("space-before", "4mm"), A("font-size", "9pt"),
                                TaxTreatmentResolver.NoteFor(g.Key.TaxTreatment))),
                        F("block", A("space-before", "8mm"), A("font-weight", "bold"), "Zahlungsinformationen"),
                        Block(invoice.CorrectionOf is null
                            ? $"Bitte überweisen Sie {Money(net + vat)} {invoice.Currency} bis zum {Date(invoice.DueDate)}."
                            : "Der Korrekturbetrag wird mit offenen Forderungen verrechnet oder erstattet."),
                        Block($"IBAN: {invoice.Iban}"),
                        string.IsNullOrWhiteSpace(invoice.Bic) ? null : Block($"BIC: {invoice.Bic}"),
                        Block($"Verwendungszweck: {invoice.Number}")))));
    }

    internal static XDocument Configuration(string jarPath)
    {
        var fontRoot = $"jar:{new Uri(Path.GetFullPath(jarPath)).AbsoluteUri}!/fonts/";
        return new XDocument(new XElement("fop", new XAttribute("version", "1.0"),
            new XElement("strict-configuration", "true"),
            new XElement("renderers", new XElement("renderer", new XAttribute("mime", "application/pdf"),
                new XElement("pdf-a-mode", "PDF/A-3b"),
                new XElement("fonts", Font("Regular", "normal"), Font("Bold", "bold"))))));

        XElement Font(string face, string weight) => new("font",
            new XAttribute("embed-url", $"{fontRoot}SourceSansPro-{face}.ttf"),
            new XElement("font-triplet", new XAttribute("name", "InvoiceSans"),
                new XAttribute("style", "normal"), new XAttribute("weight", weight)));
    }

    private static XElement Cell(string text, bool heading = false, bool right = false) =>
        F("table-cell", A("padding", "3mm 2mm"), A("border-bottom", "0.5pt solid #e7e5e4"),
            F("block", A("text-align", right ? "right" : "left"),
                A("font-weight", heading ? "bold" : "normal"), A("wrap-option", "wrap"), text));

    private static XElement Block(string text) => F("block", text);
    private static XElement F(string name, params object?[] values) => new(Fo + name, values);
    private static XAttribute A(string name, string value) => new(name, value);
    private static string Money(decimal amount) => amount.ToString("N2", Culture);
    private static string Date(DateOnly date) => date.ToString("dd.MM.yyyy", Culture);

    private static string Unit(string unit) => unit switch
    {
        "Hour" => "Std.", "Day" => "Tg.", "Kilometre" => "km", "Month" => "Mon.",
        _ => "Stk."
    };
}
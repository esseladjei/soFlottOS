using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Dtos;

namespace soFlottOS.Api.Services.BillingDocuments;

public sealed class BillingDocumentIssuer(AppDbContext db, IInvoiceDocumentEngine engine) : IBillingDocumentIssuer
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task PrepareAsync(Invoice invoice, CancellationToken cancellationToken)
    {
        var seller = JsonSerializer.Deserialize<BillingIssuer>(invoice.IssuerSnapshotJson ??
                                                               throw new InvalidOperationException(
                                                                   "Issuance requires a frozen seller."), Json)
                     ?? throw new InvalidOperationException("Invalid issuer snapshot.");
        var buyer = JsonSerializer.Deserialize<BillingBuyer>(invoice.BuyerSnapshotJson ??
                                                             throw new InvalidOperationException(
                                                                 "Issuance requires a frozen buyer."), Json)
                    ?? throw new InvalidOperationException("Invalid buyer snapshot.");
        var originalNumber = invoice.CorrectionOfId is { } originalId
            ? await db.Invoices.Where(x => x.Id == originalId).Select(x => x.InvoiceNumber)
                .SingleAsync(cancellationToken)
            : null;
        if (invoice.CorrectionOfId is not null && string.IsNullOrWhiteSpace(originalNumber))
            throw new ConflictException("The corrected invoice must have an issued invoice number.");
        if (string.IsNullOrWhiteSpace(seller.Iban) || string.IsNullOrWhiteSpace(seller.Phone) ||
            !EmailOptions.IsMailbox(seller.Email) || string.IsNullOrWhiteSpace(invoice.BuyerReference) ||
            string.IsNullOrWhiteSpace(seller.RegistrationCourt) ||
            string.IsNullOrWhiteSpace(seller.RegistrationNumber) ||
            string.IsNullOrWhiteSpace(seller.ManagingDirector))
            throw new ValidationException(
                "Complete issuer IBAN, telephone, email, commercial register, managing director and buyer reference before issuance.");
        var sign = invoice.CorrectionOfId is null ? 1m : -1m;
        var lines = invoice.Lines.OrderBy(x => x.Id).Select(x => new DocumentLine(x.Description,
            x.Quantity, x.Unit.ToString(), sign * x.UnitPrice, sign * x.NetTotal, x.VatRate, x.TaxTreatment,
            x.ServiceFrom, x.ServiceTo)).ToArray();
        var net = lines.Sum(x => x.NetTotal);
        var vat = lines.GroupBy(x => (x.TaxTreatment, x.VatRate)).Sum(g =>
            decimal.Round(g.Sum(x => x.NetTotal) * g.Key.VatRate, 2, MidpointRounding.AwayFromZero));
        if (net != sign * invoice.NetTotal || vat != sign * invoice.VatTotal ||
            net + vat != sign * invoice.GrossTotal)
            throw new InvalidOperationException("Invoice line totals do not match the frozen invoice totals.");
        var data = new InvoiceDocumentData(invoice.InvoiceNumber ??
                                           throw new InvalidOperationException(
                                               "An invoice number must be reserved before preparing documents."),
            DateOnly.FromDateTime(BusinessTime.ToLocal(invoice.IssuedAt).DateTime),
            DateOnly.FromDateTime(BusinessTime.ToLocal(invoice.DueDate).DateTime),
            invoice.Currency,
            new(seller.CompanyName, seller.Street, seller.City, seller.PostalCode, seller.CountryCode, seller.Email,
                seller.Phone, seller.VatId, seller.TaxNumber, seller.RegistrationNumber, seller.RegistrationCourt,
                seller.ManagingDirector),
            new(buyer.CompanyName, buyer.Street, buyer.City, buyer.PostalCode, buyer.CountryCode, buyer.Email,
                VatId: buyer.TaxIdNumber),
            invoice.BuyerReference, seller.Iban, seller.Bic, lines, originalNumber, invoice.CorrectionReason);
        var result = await engine.GenerateAsync(data, cancellationToken);
        db.BillingArtifacts.AddRange(
            Artifact(invoice, "xml", result.Xml, result.XmlReport),
            Artifact(invoice, "pdf", result.Pdf, result.PdfReport));
    }

    private static BillingArtifact Artifact(Invoice invoice, string format, byte[] bytes, string report) =>
        new()
        {
            Invoice = invoice, Format = format, Content = bytes,
            Sha256 = Convert.ToHexStringLower(SHA256.HashData(bytes)), ValidationReport = report
        };
}
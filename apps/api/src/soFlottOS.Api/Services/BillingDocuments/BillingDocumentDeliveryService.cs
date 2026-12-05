using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services.Email;

namespace soFlottOS.Api.Services.BillingDocuments;

public sealed record BillingSendRequest(string Email);

public sealed record BillingDispatchResponse(
    int Id,
    string Recipient,
    EmailMessageStatus Status,
    int AttemptCount,
    DateTimeOffset? SentAt,
    string? LastError);

public sealed class BillingDocumentDeliveryService(
    AppDbContext db,
    BillingInvoiceService invoices,
    EmailOptions options,
    IEmailTemplateRenderer renderer)
{
    public async Task<BillingArtifact> DownloadAsync(int id, string format, CurrentUser user, CancellationToken ct)
    {
        var invoice = await invoices.GetAuthorizedAsync(id, user, ct);
        RequireIssued(invoice);
        if (format is not ("pdf" or "xml"))
            throw new NotFoundException("Invoice document format not found.");
        var artifact = await db.BillingArtifacts.AsNoTracking().SingleOrDefaultAsync(
                           x => x.InvoiceId == id && x.Format == format, ct)
                       ?? throw new ConflictException(
                           "This invoice has no archived validated document. Historical invoices are not regenerated.");
        if (!string.Equals(artifact.Sha256, Convert.ToHexStringLower(SHA256.HashData(artifact.Content)),
                StringComparison.Ordinal))
            throw new InvalidOperationException("The archived invoice document failed its integrity check.");
        return artifact;
    }

    public async Task<BillingDispatchResponse> SendAsync(int id, BillingSendRequest request, CurrentUser user,
        CancellationToken ct)
    {
        RequireAdmin(user);
        if (!options.Enabled)
            throw new ConflictException(
                "Email delivery is disabled. Configure transactional email before sending invoices.");
        if (!EmailOptions.IsMailbox(request.Email))
            throw new ValidationException("Email", "Enter a valid recipient email address.");
        var recipient = new MailAddress(request.Email).Address.ToLowerInvariant();
        var key = Prefix(id) + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(recipient)));
        var invoice = await invoices.GetAuthorizedAsync(id, user, ct);
        RequireIssued(invoice);
        var existing = await db.EmailMessages.AsNoTracking().SingleOrDefaultAsync(x => x.DeliveryKey == key, ct);
        if (existing is not null) return Response(existing);
        var pdf = await DownloadAsync(id, "pdf", user, ct);
        var xml = await DownloadAsync(id, "xml", user, ct);
        var issuer = invoice.Issuer ?? throw new InvalidOperationException("Issued invoice has no seller snapshot.");
        var buyer = invoice.Buyer ?? throw new InvalidOperationException("Issued invoice has no buyer snapshot.");
        var locale = await db.Clients.Where(x => x.Id == invoice.ClientId)
            .Select(x => x.User == null ? null : x.User.PreferredLocale).SingleAsync(ct) ?? "de";
        var content = renderer.Render(new SharedInvoiceEmail(issuer, buyer.CompanyName,
            invoice.InvoiceNumber ?? throw new InvalidOperationException("Issued invoice has no number."),
            invoice.GrossTotal,
            invoice.DueDate ?? throw new InvalidOperationException("Issued invoice has no due date."),
            invoice.CorrectionOfId is not null,
            [
                new($"invoice-{id}.pdf", Convert.ToBase64String(pdf.Content), "application/pdf"),
                new($"invoice-{id}.xml", Convert.ToBase64String(xml.Content), "application/xml")
            ]), locale);
        var message = new EmailMessage
        {
            DeliveryKey = key, EventType = "billing.invoice.document", Recipient = recipient,
            ContentJson = JsonSerializer.Serialize(content)
        };
        db.EmailMessages.Add(message);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            db.Entry(message).State = EntityState.Detached;
            var concurrent = await db.EmailMessages.AsNoTracking().SingleOrDefaultAsync(x => x.DeliveryKey == key, ct);
            if (concurrent is null) throw;
            return Response(concurrent);
        }

        return Response(message);
    }

    public async Task<IReadOnlyList<BillingDispatchResponse>> DispatchesAsync(int id, CurrentUser user,
        CancellationToken ct)
    {
        RequireAdmin(user);
        await invoices.GetAuthorizedAsync(id, user, ct);
        var prefix = Prefix(id);
        return (await db.EmailMessages.AsNoTracking().Where(x => x.DeliveryKey.StartsWith(prefix))
            .OrderByDescending(x => x.Id).ToListAsync(ct)).Select(Response).ToArray();
    }

    private static void RequireIssued(BillingInvoiceResponse invoice)
    {
        if (!invoice.IsSharedBilling || invoice.Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled)
            throw new ConflictException("Validated documents are available only for issued shared invoices.");
    }

    private static void RequireAdmin(CurrentUser user)
    {
        if (!user.IsAdmin) throw new ForbiddenException("Only administrators may dispatch invoice documents.");
    }

    private static string Prefix(int id) => $"billing-invoice:{id}:";

    private static BillingDispatchResponse Response(EmailMessage message) =>
        new(message.Id, message.Recipient, message.Status, message.AttemptCount, message.SentAt, message.LastError);
}
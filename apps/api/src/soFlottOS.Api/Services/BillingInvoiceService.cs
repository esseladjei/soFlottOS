using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services.Pricing;

namespace soFlottOS.Api.Services;

public sealed class BillingInvoiceService(AppDbContext db, IBusinessTransaction transaction, InvoicingOptions options,
    TimeProvider clock, IBillingDocumentIssuer documents)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<BillingSettingsResponse> SettingsAsync(CancellationToken ct)
    {
        var current = await db.BillingSettings.AsNoTracking().OrderByDescending(x => x.Version).FirstOrDefaultAsync(ct);
        return current is null ? new(0, DefaultIssuer()) : new(current.Version,
            JsonSerializer.Deserialize<BillingIssuer>(current.SnapshotJson, Json)!);
    }

    public async Task<BillingSettingsResponse> SaveSettingsAsync(UpdateBillingSettingsRequest request, CancellationToken ct)
    {
        if (request.Issuer is null) throw new ValidationException("Issuer settings are required.");
        var current = await SettingsAsync(ct);
        if (current.Version != request.Version) throw new ConflictException("Settings changed; refresh and try again.");
        var next = new BillingSettings { Version = current.Version + 1, SnapshotJson = JsonSerializer.Serialize(request.Issuer, Json) };
        db.BillingSettings.Add(next);
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException) { throw new ConflictException("Settings changed; refresh and try again."); }
        return new(next.Version, request.Issuer);
    }

    public async Task<IReadOnlyList<BillingInvoiceResponse>> ListAsync(CancellationToken ct) =>
        (await Query().AsNoTracking().OrderByDescending(x => x.Id).ToListAsync(ct)).Select(Response).ToArray();

    public async Task<BillingInvoiceResponse> GetAsync(int id, CancellationToken ct) => Response(
        await Query().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Invoice not found."));

    public async Task<BillingInvoiceResponse> DraftAsync(CreateBillingInvoiceRequest r, CancellationToken ct)
    {
        if (r.WorkIds is null || r.WorkIds.Length is < 1 or > 200 || r.WorkIds.Distinct().Count() != r.WorkIds.Length ||
            r.PaymentTermsDays is < 1 or > 365 || r.BuyerReference?.Length > 200)
            throw new ValidationException("Select distinct work items and payment terms between 1 and 365 days.");
        try
        {
            return await transaction.ExecuteAsync(async () =>
            {
                var works = await db.BillableWorks.Include(x => x.Client).Where(x => r.WorkIds.Contains(x.Id)).OrderBy(x => x.Id).ToListAsync(ct);
                if (works.Count != r.WorkIds.Length || works.Any(x => x.Status != BillableWorkStatus.Approved || x.InvoiceId != null || x.SelfBilling) ||
                    works.Any(x => x.ClientId != works[0].ClientId))
                    throw new ConflictException("All work must be approved, unallocated, outgoing and belong to the same payer.");
                var invoice = new Invoice { IsSharedBilling = true, Client = works[0].Client, ClientId = works[0].ClientId,
                    ServiceType = works[0].ServiceType, TaxTreatment = works[0].TaxTreatment, Currency = "EUR",
                    Status = InvoiceStatus.Draft, PaymentTermsDays = r.PaymentTermsDays, BuyerReference = r.BuyerReference?.Trim() };
                foreach (var w in works)
                {
                    invoice.Lines.Add(new BillingLine { WorkId = w.Id, Description = w.Description, Quantity = w.Quantity,
                        Unit = w.Unit, UnitPrice = w.UnitPrice, NetTotal = Money(w.Quantity * w.UnitPrice),
                        VatRate = w.VatRate, TaxTreatment = w.TaxTreatment, ServiceFrom = w.ServiceFrom, ServiceTo = w.ServiceTo });
                    w.Invoice = invoice; w.Status = BillableWorkStatus.Allocated;
                }
                CalculateTotals(invoice);
                db.Invoices.Add(invoice);
                await db.SaveChangesAsync(ct);
                return Response(invoice);
            }, ct);
        }
        catch (DbUpdateConcurrencyException) { throw new ConflictException("Work was allocated concurrently; refresh and try again."); }
    }

    public async Task<BillingInvoiceResponse> VoidDraftAsync(int id, CancellationToken ct)
    {
        try
        {
            return await transaction.ExecuteAsync(async () =>
            {
                var invoice = await SharedAsync(id, ct);
                if (invoice.Status != InvoiceStatus.Draft) throw new ConflictException("Only a draft can be voided.");
                var works = await db.BillableWorks.Where(x => x.InvoiceId == id).ToListAsync(ct);
                foreach (var w in works) { w.InvoiceId = null; w.Status = BillableWorkStatus.Approved; }
                invoice.Status = InvoiceStatus.Cancelled;
                await db.SaveChangesAsync(ct);
                return Response(invoice);
            }, ct);
        }
        catch (DbUpdateConcurrencyException) { throw new ConflictException("Invoice changed; refresh and try again."); }
    }

    private IQueryable<Invoice> Query() => db.Invoices.Include(x => x.Client).Include(x => x.Order)
        .Include(x => x.Lines).Include(x => x.Payments);
    private async Task<Invoice> SharedAsync(int id, CancellationToken ct) =>
        await Query().SingleOrDefaultAsync(x => x.Id == id && x.IsSharedBilling, ct)
        ?? throw new NotFoundException("Shared invoice not found.");

    private static decimal Money(decimal amount) => decimal.Round(amount, 2, MidpointRounding.AwayFromZero);
    private static void CalculateTotals(Invoice invoice)
    {
        invoice.NetTotal = invoice.Lines.Sum(x => x.NetTotal);
        invoice.VatTotal = invoice.Lines.GroupBy(x => new { x.TaxTreatment, x.VatRate })
            .Sum(g => Money(g.Sum(x => x.NetTotal) * g.Key.VatRate));
        invoice.GrossTotal = invoice.NetTotal + invoice.VatTotal;
        invoice.VatRate = invoice.Lines.Select(x => x.VatRate).Distinct().Count() == 1 ? invoice.Lines.First().VatRate : 0;
    }

    private BillingIssuer DefaultIssuer() => new(options.CompanyName, options.Street, options.City, options.PostalCode,
        CountryCode(options.Country) ?? "", options.TaxIdNumber, null, options.Email, options.Phone,
        options.Iban, options.Bic, options.BankName, null, null, null);

    private static string? CountryCode(string? input)
    {
        if (string.IsNullOrWhiteSpace(input)) return null;
        var value = input.Trim();
        if (value.Equals("Deutschland", StringComparison.OrdinalIgnoreCase)) return "DE";
        if (value.Equals("UK", StringComparison.OrdinalIgnoreCase)) return "GB";
        if (value.Equals("UAE", StringComparison.OrdinalIgnoreCase)) return "AE";
        foreach (var culture in CultureInfo.GetCultures(CultureTypes.SpecificCultures))
        {
            var region = new RegionInfo(culture.Name);
            if (value.Equals(region.TwoLetterISORegionName, StringComparison.OrdinalIgnoreCase) ||
                value.Equals(region.EnglishName, StringComparison.OrdinalIgnoreCase) ||
                value.Equals(region.NativeName, StringComparison.OrdinalIgnoreCase))
                return region.TwoLetterISORegionName;
        }
        return null;
    }

    private static BillingInvoiceResponse Response(Invoice i)
    {
        var legacy = !i.IsSharedBilling;
        var lines = i.Lines.OrderBy(x => x.Id).Select(x => new BillingLineResponse(x.Id, x.Description, x.Quantity,
            x.Unit, x.UnitPrice, x.NetTotal, x.VatRate, x.TaxTreatment, x.ServiceFrom, x.ServiceTo, x.WorkId)).ToList();
        if (legacy && i.Order is not null)
        {
            var date = DateOnly.FromDateTime(i.Order.DeliveredAt?.DateTime ?? i.Order.CreatedAt.DateTime);
            lines.Add(new(0, $"Delivery {i.OrderId}", 1, PricingUnit.Delivery, i.NetTotal, i.NetTotal, i.VatRate,
                i.TaxTreatment, date, date, null));
        }
        var paid = legacy && i.Status == InvoiceStatus.Paid ? i.GrossTotal : i.Payments.Sum(x => x.Amount);
        var issuer = i.IssuerSnapshotJson is null ? null : JsonSerializer.Deserialize<BillingIssuer>(i.IssuerSnapshotJson, Json);
        var buyer = i.BuyerSnapshotJson is null ? null : JsonSerializer.Deserialize<BillingBuyer>(i.BuyerSnapshotJson, Json);
        return new(i.Id, i.InvoiceNumber, i.ClientId, buyer?.CompanyName ?? i.Client.CompanyName, i.ServiceType,
            i.Currency, i.Status, !legacy && i.Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled ? null : i.IssuedAt,
            !legacy && i.Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled ? null : i.DueDate,
            i.NetTotal, i.VatTotal, i.GrossTotal, paid, i.GrossTotal - paid, lines,
            i.Payments.OrderBy(x => x.Id).Select(x => new BillingPaymentResponse(x.Id, x.Amount, x.Reference, x.PaidAt)).ToList(),
            issuer, buyer, i.BuyerReference, i.PaymentTermsDays, i.CorrectionOfId, i.CorrectionReason);
    }
}

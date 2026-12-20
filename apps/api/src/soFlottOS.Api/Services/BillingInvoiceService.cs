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

public sealed class BillingInvoiceService(
    AppDbContext db,
    IBusinessTransaction transaction,
    InvoicingOptions options,
    TimeProvider clock,
    IBillingDocumentIssuer documents)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<BillingSettingsResponse> SettingsAsync(CancellationToken ct)
    {
        var current = await db.BillingSettings.AsNoTracking().OrderByDescending(x => x.Version).FirstOrDefaultAsync(ct);
        return current is null
            ? new(0, DefaultIssuer())
            : new(current.Version,
                JsonSerializer.Deserialize<BillingIssuer>(current.SnapshotJson, Json)!);
    }

    public async Task<BillingSettingsResponse> SaveSettingsAsync(UpdateBillingSettingsRequest request,
        CancellationToken ct)
    {
        if (request.Issuer is null) throw new ValidationException("Issuer settings are required.");
        var current = await SettingsAsync(ct);
        if (current.Version != request.Version) throw new ConflictException("Settings changed; refresh and try again.");
        var next = new BillingSettings
            { Version = current.Version + 1, SnapshotJson = JsonSerializer.Serialize(request.Issuer, Json) };
        db.BillingSettings.Add(next);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("Settings changed; refresh and try again.");
        }

        return new(next.Version, request.Issuer);
    }

    public async Task<IReadOnlyList<BillingInvoiceResponse>> ListAsync(CancellationToken ct)
    {
        var invoices = await Query().AsNoTracking().OrderByDescending(x => x.Id).ToListAsync(ct);
        var issuer = invoices.Any(x =>
            x.IsSharedBilling && x.Status == InvoiceStatus.Draft && x.IssuerSnapshotJson is null)
            ? (await SettingsAsync(ct)).Issuer
            : null;
        return invoices.Select(x => Response(x, issuer)).ToArray();
    }

    public async Task<BillingInvoiceResponse> GetAsync(int id, CancellationToken ct) => await ResponseAsync(
        await Query().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct) ??
        throw new NotFoundException("Invoice not found."), ct);

    public async Task<IReadOnlyList<BillingInvoiceResponse>> ListMineAsync(CurrentUser user, CancellationToken ct) =>
        (await Query().AsNoTracking().Where(x => x.Client.UserId == user.UserId &&
                                                 x.Status != InvoiceStatus.Draft && x.Status != InvoiceStatus.Cancelled)
            .OrderByDescending(x => x.Id).ToListAsync(ct)).Select(x => Response(x)).ToArray();

    public async Task<BillingInvoiceResponse?> GetForOrderAsync(int orderId, CurrentUser user, CancellationToken ct)
    {
        var order = await db.Orders.AsNoTracking()
            .Where(x => x.Id == orderId)
            .Select(x => new { x.ClientId, ClientUserId = x.Client.UserId })
            .SingleOrDefaultAsync(ct) ?? throw new NotFoundException("Order not found.");
        if (!user.IsAdmin && (!user.IsClient || order.ClientUserId != user.UserId))
            throw new ForbiddenException("You may only view invoices for your own orders.");

        var invoiceId = await db.BillableWorks
            .Where(x => x.ClientId == order.ClientId && x.Kind == BillableWorkKind.Delivery &&
                        x.Reference == $"order:{orderId}")
            .Select(x => x.InvoiceId)
            .SingleOrDefaultAsync(ct);
        if (invoiceId is null) return null;

        var invoice = await Query().AsNoTracking().SingleOrDefaultAsync(x =>
            x.Id == invoiceId && x.IsSharedBilling &&
            x.Status != InvoiceStatus.Draft && x.Status != InvoiceStatus.Cancelled, ct);
        return invoice is null ? null : await ResponseAsync(invoice, ct);
    }

    public async Task<BillingInvoiceResponse> GetAuthorizedAsync(int id, CurrentUser user, CancellationToken ct)
    {
        var invoice = await Query().AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, ct)
                      ?? throw new NotFoundException("Invoice not found.");
        if (!user.IsAdmin && (!user.IsClient || invoice.Client.UserId != user.UserId ||
                              invoice.Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled))
            throw new ForbiddenException("You may only view your own issued invoices.");
        return await ResponseAsync(invoice, ct);
    }

    public async Task<BillingInvoiceResponse> DraftAsync(CreateBillingInvoiceRequest r, CancellationToken ct)
    {
        if (r.WorkIds is null || r.WorkIds.Length is < 1 or > 200 || r.WorkIds.Distinct().Count() != r.WorkIds.Length ||
            r.PaymentTermsDays is < 1 or > 365 || string.IsNullOrWhiteSpace(r.BuyerReference) ||
            r.BuyerReference.Length > 200)
            throw new ValidationException(
                "Select distinct work items, a buyer reference and payment terms between 1 and 365 days.");
        try
        {
            return await transaction.ExecuteAsync(async () =>
            {
                var works = await db.BillableWorks.Include(x => x.Client).Where(x => r.WorkIds.Contains(x.Id))
                    .OrderBy(x => x.Id).ToListAsync(ct);
                if (works.Count != r.WorkIds.Length || works.Any(x =>
                        x.Status != BillableWorkStatus.Approved || x.InvoiceId != null || x.SelfBilling) ||
                    works.Any(x => x.ClientId != works[0].ClientId || x.TaxTreatment != works[0].TaxTreatment))
                    throw new ConflictException(
                        "All work must be approved, unallocated, outgoing and have the same payer and tax treatment.");
                var invoice = new Invoice
                {
                    IsSharedBilling = true, Client = works[0].Client, ClientId = works[0].ClientId,
                    ServiceType = works[0].ServiceType, TaxTreatment = works[0].TaxTreatment, Currency = "EUR",
                    Status = InvoiceStatus.Draft, PaymentTermsDays = r.PaymentTermsDays,
                    BuyerReference = r.BuyerReference?.Trim()
                };
                foreach (var w in works)
                {
                    AddWorkLines(invoice, w);
                    w.Invoice = invoice;
                    w.Status = BillableWorkStatus.Allocated;
                }

                CalculateTotals(invoice);
                if (invoice.GrossTotal > 99999999.99m)
                    throw new ValidationException("Invoice total exceeds the supported amount.");
                db.Invoices.Add(invoice);
                await db.SaveChangesAsync(ct);
                return await ResponseAsync(invoice, ct);
            }, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Work was allocated concurrently; refresh and try again.");
        }
    }

    public async Task<IReadOnlyList<BillingInvoiceResponse>> PrepareDraftsAsync(PrepareBillingDraftsRequest r,
        CancellationToken ct)
    {
        var today = DateOnly.FromDateTime(BusinessTime.ToLocal(clock.GetUtcNow()).DateTime);
        if (r.Through == default || r.Through > today || r.PaymentTermsDays is < 1 or > 365 ||
            r.BuyerReference?.Length > 200)
            throw new ValidationException("Enter a completed-through date and payment terms between 1 and 365 days.");
        try
        {
            return await transaction.ExecuteAsync<IReadOnlyList<BillingInvoiceResponse>>(async () =>
            {
                var works = await db.BillableWorks.Include(x => x.Client)
                    .Where(x => x.Status == BillableWorkStatus.Approved && x.InvoiceId == null && !x.SelfBilling &&
                                x.ServiceTo <= r.Through)
                    .OrderBy(x => x.ClientId).ThenBy(x => x.TaxTreatment).ThenBy(x => x.Id).Take(1000).ToListAsync(ct);
                var invoices = new List<Invoice>();
                foreach (var group in works.GroupBy(x => new { x.ClientId, x.TaxTreatment }))
                foreach (var chunk in group.Chunk(200))
                {
                    var first = chunk[0];
                    var invoice = new Invoice
                    {
                        IsSharedBilling = true, Client = first.Client, ClientId = first.ClientId,
                        ServiceType = first.ServiceType, TaxTreatment = first.TaxTreatment, Currency = "EUR",
                        Status = InvoiceStatus.Draft, PaymentTermsDays = r.PaymentTermsDays,
                        BuyerReference = string.IsNullOrWhiteSpace(r.BuyerReference) ? null : r.BuyerReference.Trim()
                    };
                    foreach (var work in chunk)
                    {
                        AddWorkLines(invoice, work);
                        work.Invoice = invoice;
                        work.Status = BillableWorkStatus.Allocated;
                    }

                    CalculateTotals(invoice);
                    if (invoice.GrossTotal > 99999999.99m)
                        throw new ValidationException("A draft total exceeds the supported amount.");
                    db.Invoices.Add(invoice);
                    invoices.Add(invoice);
                }

                await db.SaveChangesAsync(ct);
                var issuer = invoices.Count == 0 ? null : (await SettingsAsync(ct)).Issuer;
                return invoices.Select(x => Response(x, issuer)).ToArray();
            }, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Work was allocated concurrently; refresh and try again.");
        }
    }

    public async Task<BillingInvoiceResponse> UpdateBuyerReferenceAsync(int id, UpdateBuyerReferenceRequest request,
        CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.BuyerReference) || request.BuyerReference.Length > 200)
            throw new ValidationException("A buyer reference is required (maximum 200 characters).");
        var invoice = await SharedAsync(id, ct);
        if (invoice.Status != InvoiceStatus.Draft) throw new ConflictException("Only a draft can be changed.");
        invoice.BuyerReference = request.BuyerReference.Trim();
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Invoice changed; refresh and try again.");
        }

        return await ResponseAsync(invoice, ct);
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
                foreach (var w in works)
                {
                    w.InvoiceId = null;
                    w.Status = BillableWorkStatus.Approved;
                }

                invoice.Status = InvoiceStatus.Cancelled;
                await db.SaveChangesAsync(ct);
                return Response(invoice);
            }, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Invoice changed; refresh and try again.");
        }
    }

    public async Task<BillingInvoiceResponse> IssueAsync(int id, CancellationToken ct)
    {
        try
        {
            return await transaction.ExecuteAsync(async () =>
            {
                var invoice = await SharedAsync(id, ct);
                if (invoice.Status != InvoiceStatus.Draft) throw new ConflictException("Only a draft can be issued.");
                if (string.IsNullOrWhiteSpace(invoice.BuyerReference))
                    throw new ValidationException("A buyer reference is required before issuance.");
                if (invoice.Lines.Count == 0 || invoice.Currency != "EUR")
                    throw new ValidationException("Invoice needs EUR lines.");
                var issuer = invoice.IssuerSnapshotJson is null
                    ? (await SettingsAsync(ct)).Issuer
                    : JsonSerializer.Deserialize<BillingIssuer>(invoice.IssuerSnapshotJson, Json)!;
                ValidateIssuer(issuer);
                var buyer = invoice.BuyerSnapshotJson is null
                    ? Buyer(invoice.Client)
                    : JsonSerializer.Deserialize<BillingBuyer>(invoice.BuyerSnapshotJson, Json)!;
                var workIds = invoice.Lines.Where(x => x.WorkId != null).Select(x => x.WorkId!.Value).Distinct().ToArray();
                var works = await db.BillableWorks.Where(x => workIds.Contains(x.Id)).ToListAsync(ct);
                if (invoice.CorrectionOfId is null && (works.Count != workIds.Length ||
                                                       works.Any(x =>
                                                           x.InvoiceId != id ||
                                                           x.Status != BillableWorkStatus.Allocated || x.SelfBilling)))
                    throw new ConflictException("The invoice no longer reserves all of its approved work.");
                foreach (var work in works)
                    BillingWorkService.ValidateTax(invoice.Client, work.TaxTreatment, work.TaxEvidence);
                if (invoice.Lines.Any(x => x.TaxTreatment == TaxTreatment.ReverseChargeEu) &&
                    (string.IsNullOrWhiteSpace(buyer.TaxIdNumber) || buyer.TaxIdNumber.Trim().Length < 4))
                    throw new ValidationException("Reverse charge requires the buyer's VAT ID.");
                var now = clock.GetUtcNow();
                var year = BusinessTime.ToLocal(now).Year;
                if (invoice.CorrectionOfId is { } originalId)
                {
                    var original = await db.Invoices.SingleAsync(x => x.Id == originalId, ct);
                    db.Entry(original).Property(x => x.UpdatedAt).IsModified = true;
                }

                var counter = await db.BillingNumberCounters.SingleOrDefaultAsync(x => x.Year == year, ct);
                if (counter is null)
                {
                    counter = new BillingNumberCounter { Year = year, NextValue = options.StartingSequence };
                    db.BillingNumberCounters.Add(counter);
                }

                var number = counter.NextValue++;
                invoice.InvoiceNumber = $"{options.Prefix}-BILL-{year}-{number:D4}";
                if (invoice.InvoiceNumber.Length > 50) throw new ValidationException("Invoice prefix is too long.");
                invoice.IssuerSnapshotJson = JsonSerializer.Serialize(issuer, Json);
                invoice.BuyerSnapshotJson = JsonSerializer.Serialize(buyer, Json);
                invoice.IssuedAt = now;
                invoice.DueDate = now.AddDays(invoice.PaymentTermsDays);
                invoice.Status = InvoiceStatus.Sent;
                await documents.PrepareAsync(invoice, ct);
                await db.SaveChangesAsync(ct);
                return Response(invoice);
            }, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Invoice or numbering changed; refresh and try again.");
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("Invoice number was allocated concurrently; retry issuance.");
        }
    }

    public async Task<BillingInvoiceResponse> PaymentAsync(int id, BillingPaymentRequest r, CancellationToken ct)
    {
        if (r.Amount <= 0 || decimal.Round(r.Amount, 2) != r.Amount || string.IsNullOrWhiteSpace(r.Reference) ||
            r.Reference.Trim().Length > 200 || r.PaidAt == default)
            throw new ValidationException("A positive amount, payment reference and payment date are required.");
        try
        {
            return await transaction.ExecuteAsync(async () =>
            {
                var invoice = await SharedAsync(id, ct);
                if (invoice.Status is not (InvoiceStatus.Sent or InvoiceStatus.Overdue) ||
                    invoice.CorrectionOfId != null)
                    throw new ConflictException("Payments require an unpaid issued invoice.");
                if (invoice.Payments.Any(x => x.Reference == r.Reference.Trim()))
                    throw new ConflictException("This payment reference is already recorded.");
                var paid = invoice.Payments.Sum(x => x.Amount);
                var credited = invoice.Corrections
                    .Where(x => x.Status is not (InvoiceStatus.Draft or InvoiceStatus.Cancelled))
                    .Sum(x => x.GrossTotal);
                if (r.Amount > invoice.GrossTotal + credited - paid)
                    throw new ValidationException("Payment exceeds the outstanding balance.");
                invoice.Payments.Add(new BillingPayment
                    { Amount = r.Amount, Reference = r.Reference.Trim(), PaidAt = r.PaidAt });
                if (paid + r.Amount == invoice.GrossTotal)
                {
                    invoice.Status = InvoiceStatus.Paid;
                    invoice.PaidAt = r.PaidAt;
                }

                db.Entry(invoice).Property(x => x.UpdatedAt).IsModified = true;
                await db.SaveChangesAsync(ct);
                return Response(invoice);
            }, ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Invoice changed; refresh and try again.");
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("Payment reference is already recorded.");
        }
    }

    public async Task<BillingInvoiceResponse> CreditAsync(int id, BillingCreditRequest r, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.Reason) || r.Reason.Length > 2000)
            throw new ValidationException("A correction reason is required.");
        try
        {
            return await transaction.ExecuteAsync(async () =>
            {
                var original = await SharedAsync(id, ct);
                if (original.Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled ||
                    original.CorrectionOfId != null)
                    throw new ConflictException("Only an issued invoice can be corrected.");
                if (await db.Invoices.AnyAsync(x => x.CorrectionOfId == id && x.Status != InvoiceStatus.Cancelled, ct))
                    throw new ConflictException("This invoice already has a correction.");
                var credit = new Invoice
                {
                    IsSharedBilling = true, Client = original.Client, ClientId = original.ClientId,
                    ServiceType = original.ServiceType, TaxTreatment = original.TaxTreatment, Currency = "EUR",
                    Status = InvoiceStatus.Draft, PaymentTermsDays = original.PaymentTermsDays,
                    BuyerReference = original.BuyerReference, CorrectionOfId = id, CorrectionReason = r.Reason.Trim(),
                    IssuerSnapshotJson = original.IssuerSnapshotJson, BuyerSnapshotJson = original.BuyerSnapshotJson
                };
                foreach (var line in original.Lines)
                    credit.Lines.Add(new BillingLine
                    {
                        Description = line.Description, Quantity = line.Quantity, Unit = line.Unit,
                        UnitPrice = -line.UnitPrice, NetTotal = -line.NetTotal, VatRate = line.VatRate,
                        TaxTreatment = line.TaxTreatment,
                        ServiceFrom = line.ServiceFrom, ServiceTo = line.ServiceTo
                    });
                CalculateTotals(credit);
                db.Invoices.Add(credit);
                await db.SaveChangesAsync(ct);
                return Response(credit);
            }, ct);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("This invoice already has a correction.");
        }
    }

    private static void ValidateIssuer(BillingIssuer issuer)
    {
        if (string.IsNullOrWhiteSpace(issuer.CompanyName) || string.IsNullOrWhiteSpace(issuer.Street) ||
            string.IsNullOrWhiteSpace(issuer.City) || string.IsNullOrWhiteSpace(issuer.PostalCode) ||
            CountryCode(issuer.CountryCode) is null || string.IsNullOrWhiteSpace(issuer.Email) ||
            string.IsNullOrWhiteSpace(issuer.Phone) || string.IsNullOrWhiteSpace(issuer.Iban) ||
            (string.IsNullOrWhiteSpace(issuer.TaxNumber) && string.IsNullOrWhiteSpace(issuer.VatId)))
            throw new ValidationException(
                "Complete issuer name, address, country, email, phone, IBAN and tax number or VAT ID before issuance.");
    }

    private static BillingBuyer Buyer(Client client)
    {
        var country = CountryCode(client.Country);
        if (string.IsNullOrWhiteSpace(client.CompanyName) || string.IsNullOrWhiteSpace(client.Street) ||
            string.IsNullOrWhiteSpace(client.City) || string.IsNullOrWhiteSpace(client.PostalCode) || country is null)
            throw new ValidationException("Complete the buyer's name, address and country before issuance.");
        return new(client.CompanyName, client.Street, client.City, client.PostalCode, country, client.TaxIdNumber,
            client.Email);
    }

    private IQueryable<Invoice> Query() => db.Invoices.Include(x => x.Client).Include(x => x.Order)
        .Include(x => x.Lines).Include(x => x.Payments).Include(x => x.Corrections);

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
        invoice.VatRate = invoice.Lines.Select(x => x.VatRate).Distinct().Count() == 1
            ? invoice.Lines.First().VatRate
            : 0;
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

    private async Task<BillingInvoiceResponse> ResponseAsync(Invoice invoice, CancellationToken ct) =>
        Response(invoice,
            invoice.IsSharedBilling && invoice.Status == InvoiceStatus.Draft && invoice.IssuerSnapshotJson is null
                ? (await SettingsAsync(ct)).Issuer
                : null);

    private static void AddWorkLines(Invoice invoice, BillableWork work)
    {
        foreach (var line in BillingSellingPrices.Read(work))
            invoice.Lines.Add(new BillingLine
            {
                WorkId = work.Id, Description = line.Description, Quantity = line.Quantity, Unit = line.Unit,
                UnitPrice = line.UnitPrice, NetTotal = line.NetTotal, VatRate = work.VatRate,
                TaxTreatment = work.TaxTreatment, ServiceFrom = work.ServiceFrom, ServiceTo = work.ServiceTo
            });
    }

    private static BillingInvoiceResponse Response(Invoice i, BillingIssuer? provisionalIssuer = null)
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
        var provisional = i.IsSharedBilling && i.Status == InvoiceStatus.Draft && i.IssuerSnapshotJson is null;
        var issuer = i.IssuerSnapshotJson is null
            ? provisionalIssuer
            : JsonSerializer.Deserialize<BillingIssuer>(i.IssuerSnapshotJson, Json);
        var buyer = i.BuyerSnapshotJson is null
            ? provisional
                ? new BillingBuyer(i.Client.CompanyName, i.Client.Street, i.Client.City,
                    i.Client.PostalCode, CountryCode(i.Client.Country) ?? i.Client.Country, i.Client.TaxIdNumber,
                    i.Client.Email)
                : null
            : JsonSerializer.Deserialize<BillingBuyer>(i.BuyerSnapshotJson, Json);
        var credited = i.Corrections.Where(x => x.Status is not (InvoiceStatus.Draft or InvoiceStatus.Cancelled))
            .Sum(x => x.GrossTotal);
        return new(i.Id, i.InvoiceNumber, i.ClientId, buyer?.CompanyName ?? i.Client.CompanyName, i.ServiceType,
            i.Currency, i.Status,
            !legacy && i.Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled ? null : i.IssuedAt,
            !legacy && i.Status is InvoiceStatus.Draft or InvoiceStatus.Cancelled ? null : i.DueDate,
            i.NetTotal, i.VatTotal, i.GrossTotal, paid, i.GrossTotal + credited - paid, lines,
            i.Payments.OrderBy(x => x.Id).Select(x => new BillingPaymentResponse(x.Id, x.Amount, x.Reference, x.PaidAt))
                .ToList(),
            issuer, buyer, i.BuyerReference, i.PaymentTermsDays, i.CorrectionOfId, i.CorrectionReason,
            i.IsSharedBilling, provisional);
    }
}
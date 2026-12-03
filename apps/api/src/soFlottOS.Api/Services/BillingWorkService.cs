using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services.Pricing;

namespace soFlottOS.Api.Services;

public sealed class BillingWorkService(AppDbContext db, TimeProvider clock)
{
    public async Task<IReadOnlyList<BillingWorkResponse>> ListAsync(CancellationToken ct) =>
        (await db.BillableWorks.AsNoTracking().Include(x => x.Client).OrderByDescending(x => x.Id).ToListAsync(ct))
        .Select(Response).ToArray();

    public async Task<int> SyncDeliveriesAsync(CancellationToken ct)
    {
        var orders = await db.Orders.Include(x => x.Client).Include(x => x.ProofOfDelivery)
            .Where(x => x.Status == OrderStatus.Delivered && x.DeliveredAt != null && x.ProofOfDelivery != null &&
                        x.InvoiceId == null && !db.Invoices.Any(i => i.OrderId == x.Id))
            .ToListAsync(ct);
        var count = 0;
        foreach (var order in orders)
        {
            var reference = $"order:{order.Id}";
            if (await db.BillableWorks.AnyAsync(x => x.Kind == BillableWorkKind.Delivery && x.Reference == reference,
                    ct))
                continue;
            var date = DateOnly.FromDateTime(BusinessTime.ToLocal(order.DeliveredAt!.Value).DateTime);
            var work = new BillableWork
            {
                ClientId = order.ClientId, Client = order.Client, Kind = BillableWorkKind.Delivery,
                Reference = reference,
                Description = $"Delivery {order.Id}: {order.PickupAddress} – {order.DropoffAddress}",
                ServiceType = order.ServiceType, ServiceFrom = date, ServiceTo = date, Quantity = 1,
                Unit = PricingUnit.Delivery,
                UnitPrice = order.NetPrice, VatRate = order.VatRate, TaxTreatment = order.TaxTreatment,
                Evidence = $"Proof of delivery for order {order.Id}; recipient {order.ProofOfDelivery!.RecipientName}",
                PricingSnapshot = JsonSerializer.Serialize(new
                    { source = "order", orderId = order.Id, order.NetPrice, order.VatRate, order.TaxTreatment })
            };
            db.BillableWorks.Add(work);
            try
            {
                await db.SaveChangesAsync(ct);
                count++;
            }
            catch (DbUpdateException)
            {
                db.Entry(work).State = EntityState.Detached;
                if (!await db.BillableWorks.AnyAsync(
                        x => x.Kind == BillableWorkKind.Delivery && x.Reference == reference, ct))
                    throw;
            }
        }

        return count;
    }

    public async Task<BillingWorkResponse> CreateAsync(CreateBillableWorkRequest r, CancellationToken ct)
    {
        if (!Enum.IsDefined(r.Kind) || !Enum.IsDefined(r.ServiceType) || !Enum.IsDefined(r.Unit) ||
            r.Kind == BillableWorkKind.Delivery || r.TaxTreatment is null || !Enum.IsDefined(r.TaxTreatment.Value))
            throw new ValidationException(
                "Valid work kind, service, unit and explicit tax treatment are required; deliveries are synced.");
        if (string.IsNullOrWhiteSpace(r.Reference) || r.Reference.Trim().Length > 200 ||
            string.IsNullOrWhiteSpace(r.Description) || r.Description.Length > 2000 ||
            r.ServiceFrom == default || r.ServiceTo < r.ServiceFrom ||
            r.ServiceTo > DateOnly.FromDateTime(BusinessTime.ToLocal(clock.GetUtcNow()).DateTime) ||
            r.Quantity <= 0 || r.Quantity > 1000000 || decimal.Round(r.Quantity, 4) != r.Quantity)
            throw new ValidationException(
                "A reference, description, valid service period and positive quantity are required.");
        var client = await db.Clients.FindAsync([r.ClientId], ct) ?? throw new NotFoundException("Client not found.");
        ValidateTax(client, r.TaxTreatment.Value, r.TaxEvidence);
        decimal price;
        string snapshot;
        if (r.Kind == BillableWorkKind.Manual)
        {
            if (r.ExpressContractId != null || r.DigitalContractId != null || r.UnitPrice is null or < 0 or > 1000000 ||
                decimal.Round(r.UnitPrice.Value, 4) != r.UnitPrice || string.IsNullOrWhiteSpace(r.ManualReason))
                throw new ValidationException(
                    "Manual work requires a reason and a valid manual price, without a contract.");
            price = r.UnitPrice.Value;
            snapshot = JsonSerializer.Serialize(new { source = "manual", price, reason = r.ManualReason.Trim() });
        }
        else
        {
            if (r.UnitPrice != null || (r.ExpressContractId is null) == (r.DigitalContractId is null))
                throw new ValidationException("Contract work requires exactly one contract and uses its frozen price.");
            snapshot = await ContractSnapshotAsync(r, ct);
            var profile = JsonSerializer
                              .Deserialize<ContractPricingSnapshot>(snapshot, ExpressContractPricingService.JsonOptions)
                              ?.Profile
                          ?? throw new ConflictException("The agreed pricing snapshot is unavailable.");
            if (!string.Equals(profile.Currency, "EUR", StringComparison.OrdinalIgnoreCase))
                throw new ValidationException("Only EUR is supported.");
            if (profile.Strategy == PricingStrategyType.FixedPrice &&
                r.Unit is PricingUnit.Fixed or PricingUnit.Project &&
                r.Quantity == 1 && profile.FixedPrice is >= 0 and <= 1000000 &&
                profile.Rates.Count == 0 &&
                (profile.MinimumPrice is null || profile.MinimumPrice <= profile.FixedPrice))
            {
                price = profile.FixedPrice.Value;
            }
            else if (profile.Strategy == PricingStrategyType.RateCard && !(profile.MinimumPrice > 0))
            {
                var rates = profile.Rates.Where(x => x.Unit == r.Unit).ToList();
                if (profile.Rates.Count != 1 || rates.Count != 1 || rates[0].IncludedQuantity != 0 ||
                    rates[0].Rate < 0 || rates[0].Rate > 1000000)
                    throw new ValidationException(
                        "The agreed snapshot must contain exactly one rate for this unit without an included allowance.");
                price = rates[0].Rate;
            }
            else
                throw new ValidationException(
                    "Use a simple rate card or one fixed-price project item from the agreement.");
        }

        var work = new BillableWork
        {
            Client = client, ClientId = client.Id, ServiceType = r.ServiceType, Kind = r.Kind,
            Reference = r.Reference.Trim(), Description = r.Description.Trim(), ServiceFrom = r.ServiceFrom,
            ServiceTo = r.ServiceTo,
            Quantity = r.Quantity, Unit = r.Unit, UnitPrice = price, TaxTreatment = r.TaxTreatment.Value,
            VatRate = r.TaxTreatment == TaxTreatment.StandardGermanVat ? .19m : 0m, TaxEvidence = r.TaxEvidence?.Trim(),
            PricingSnapshot = snapshot, ExpressContractId = r.ExpressContractId,
            DigitalContractId = r.DigitalContractId,
            Evidence = r.Evidence?.Trim(), ManualReason = r.ManualReason?.Trim(), SelfBilling = r.SelfBilling
        };
        if (await db.BillableWorks.AnyAsync(x => x.Kind == work.Kind && x.Reference == work.Reference, ct))
            throw new ConflictException("This work reference already exists for this kind.");
        db.BillableWorks.Add(work);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new ConflictException("This work could not be recorded; the reference may already exist.");
        }

        return Response(work);
    }

    private async Task<string> ContractSnapshotAsync(CreateBillableWorkRequest r, CancellationToken ct)
    {
        if (r.ExpressContractId is { } expressId)
        {
            if (r.Kind is not (BillableWorkKind.Route or BillableWorkKind.Assignment or BillableWorkKind.Recurring))
                throw new ValidationException("This work kind is not supported by an Express contract.");
            var contract = await db.ExpressContracts.AsNoTracking().Include(x => x.Rates)
                               .SingleOrDefaultAsync(x => x.Id == expressId, ct)
                           ?? throw new NotFoundException("Contract not found.");
            if (contract.ClientId != r.ClientId || contract.ServiceType != r.ServiceType ||
                contract.Status != "Active" ||
                contract.StartDate > r.ServiceFrom || (contract.EndDate != null && contract.EndDate < r.ServiceTo))
                throw new ValidationException("The active contract must match the payer, service and work period.");
            var rates = contract.Rates.Where(x =>
                x.ApprovedAt != null && x.EffectiveFrom <= r.ServiceFrom &&
                (x.EffectiveTo == null || x.EffectiveTo >= r.ServiceTo)).ToList();
            if (rates.Count != 1 || rates[0].CalculationSnapshotJson is null)
                throw new ValidationException("One approved frozen contract price must cover the entire period.");
            return rates[0].CalculationSnapshotJson!;
        }

        if (r.Kind is not (BillableWorkKind.Timesheet or BillableWorkKind.Milestone or BillableWorkKind.Recurring))
            throw new ValidationException("This work kind is not supported by a Digital contract.");
        var digital = await db.DigitalContracts.AsNoTracking().Include(x => x.Rates)
                          .SingleOrDefaultAsync(x => x.Id == r.DigitalContractId, ct)
                      ?? throw new NotFoundException("Contract not found.");
        if ((digital.ClientId != r.ClientId && digital.IntermediaryId != r.ClientId) ||
            digital.ServiceType != r.ServiceType || digital.Status != "Active" ||
            digital.StartDate > r.ServiceFrom || (digital.EndDate != null && digital.EndDate < r.ServiceTo) ||
            !string.Equals(digital.Currency, "EUR", StringComparison.OrdinalIgnoreCase))
            throw new ValidationException("The active EUR contract must match the payer, service and work period.");
        var digitalRates = digital.Rates.Where(x =>
            x.EffectiveFrom <= r.ServiceFrom && (x.EffectiveTo == null || x.EffectiveTo >= r.ServiceTo)).ToList();
        if (digitalRates.Count != 1)
            throw new ValidationException("One approved frozen contract price must cover the entire period.");
        return digitalRates[0].SnapshotJson;
    }

    internal static void ValidateTax(Client client, TaxTreatment treatment, string? evidence)
    {
        if (!Enum.IsDefined(treatment)) throw new ValidationException("A valid tax treatment is required.");
        if (treatment != TaxTreatment.StandardGermanVat && string.IsNullOrWhiteSpace(evidence))
            throw new ValidationException("Evidence for the tax decision is required.");
        var vat = client.TaxIdNumber?.Trim().ToUpperInvariant();
        if (treatment == TaxTreatment.ReverseChargeEu &&
            (vat is null || !Regex.IsMatch(vat,
                "^(AT|BE|BG|HR|CY|CZ|DK|EE|FI|FR|EL|HU|IE|IT|LV|LT|LU|MT|NL|PL|PT|RO|SK|SI|ES|SE)[A-Z0-9]{2,12}$",
                RegexOptions.CultureInvariant)))
            throw new ValidationException("Reverse charge requires the buyer's VAT ID and validation evidence.");
    }

    public async Task<BillingWorkResponse> ApproveAsync(int id, string? evidence, CurrentUser user,
        CancellationToken ct, string? taxEvidence = null)
    {
        var work = await GetAsync(id, ct);
        if (work.Status is not (BillableWorkStatus.Pending or BillableWorkStatus.Held))
            throw new ConflictException("Only pending or held work can be approved.");
        if (string.IsNullOrWhiteSpace(evidence)) throw new ValidationException("Approval evidence is required.");
        var decisionEvidence = string.IsNullOrWhiteSpace(taxEvidence) ? work.TaxEvidence : taxEvidence.Trim();
        ValidateTax(work.Client, work.TaxTreatment, decisionEvidence);
        work.TaxEvidence = decisionEvidence;
        work.ApprovalEvidence = evidence.Trim();
        work.HoldReason = null;
        work.ApprovedByUserId = user.UserId;
        work.ApprovedAt = clock.GetUtcNow();
        work.Status = BillableWorkStatus.Approved;
        await SaveAsync(ct);
        return Response(work);
    }

    public async Task<BillingWorkResponse> HoldAsync(int id, string? reason, CancellationToken ct)
    {
        var work = await GetAsync(id, ct);
        if (work.Status is not (BillableWorkStatus.Pending or BillableWorkStatus.Approved or BillableWorkStatus.Held))
            throw new ConflictException("Allocated or settled work cannot be held.");
        if (string.IsNullOrWhiteSpace(reason)) throw new ValidationException("A hold reason is required.");
        work.Status = BillableWorkStatus.Held;
        work.HoldReason = reason.Trim();
        work.ApprovedByUserId = null;
        work.ApprovedAt = null;
        await SaveAsync(ct);
        return Response(work);
    }

    public async Task<BillingWorkResponse> SettleAsync(int id, SelfBillingSettlementRequest r, CancellationToken ct)
    {
        var work = await GetAsync(id, ct);
        if (!work.SelfBilling || work.Status != BillableWorkStatus.Approved)
            throw new ConflictException("Only approved self-billing work can be settled.");
        if (string.IsNullOrWhiteSpace(r.Reference) || string.IsNullOrWhiteSpace(r.Evidence) ||
            r.Amount <= 0 || r.ReceivedAt == default || decimal.Round(r.Amount, 2) != r.Amount)
            throw new ValidationException("A settlement reference, amount, date and evidence are required.");
        var net = decimal.Round(work.Quantity * work.UnitPrice, 2, MidpointRounding.AwayFromZero);
        var expected = net + decimal.Round(net * work.VatRate, 2, MidpointRounding.AwayFromZero);
        if (r.Amount != expected)
            throw new ConflictException(
                "The settlement differs from the agreed gross amount; hold and reconcile the work.");
        db.SelfBillingSettlements.Add(new()
        {
            WorkId = id, Reference = r.Reference.Trim(), Amount = r.Amount,
            ReceivedAt = r.ReceivedAt, Evidence = r.Evidence.Trim()
        });
        work.Status = BillableWorkStatus.Settled;
        await SaveAsync(ct);
        return Response(work);
    }

    private async Task<BillableWork> GetAsync(int id, CancellationToken ct) =>
        await db.BillableWorks.Include(x => x.Client).SingleOrDefaultAsync(x => x.Id == id, ct)
        ?? throw new NotFoundException("Work not found.");

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("Work changed; refresh and try again.");
        }
    }

    internal static BillingWorkResponse Response(BillableWork w) => new(w.Id, w.ClientId, w.Client.CompanyName,
        w.ServiceType,
        w.Kind, w.Reference, w.Description, w.ServiceFrom, w.ServiceTo, w.Quantity, w.Unit, w.UnitPrice,
        decimal.Round(w.Quantity * w.UnitPrice, 2, MidpointRounding.AwayFromZero), w.VatRate, w.TaxTreatment,
        w.TaxEvidence, JsonSerializer.Deserialize<JsonElement>(w.PricingSnapshot), w.ExpressContractId,
        w.DigitalContractId,
        w.Evidence, w.ManualReason, w.SelfBilling, w.Status, w.InvoiceId, w.HoldReason, w.ApprovedByUserId,
        w.ApprovedAt, w.ApprovalEvidence);
}
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Domain.Entities.Pricing;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Dtos.Pricing;
using soFlottOS.Api.Services.Pricing;

namespace soFlottOS.Api.Services;

public sealed class ExpressContractService(AppDbContext db, TimeProvider clock, ExpressContractPricingService pricing)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };
    private static readonly string[] Statuses = ["Draft", "PendingSignature", "Active", "Suspended", "Expired", "Terminated"];

    public async Task<IReadOnlyList<ExpressContractResponse>> ListAsync(ServiceType serviceType, CancellationToken ct)
    {
        if (serviceType != ServiceType.OnDemandDelivery) ValidateService(serviceType);
        var records = await Query().Where(c => c.ServiceType == serviceType).OrderBy(c => c.Reference).ToListAsync(ct);
        return records.Select(ToResponse).ToList();
    }

    public async Task<ExpressContractResponse> SaveAsync(int? id, SaveExpressContractRequest request, CurrentUser user, CancellationToken ct)
    {
        ValidateService(request.ServiceType);
        Required(request.Reference, 100, "Contract reference");
        Required(request.AgreementType, 150, "Agreement type");
        Required(request.Title, 250, "Title");
        if (!Statuses.Contains(request.Status)) throw new ValidationException("Invalid contract status.");
        if (request.StartDate == default || request.EndDate < request.StartDate)
            throw new ValidationException("A valid start date and end date are required.");
        CheckLength(request.RenewalConditions, 1000, "Renewal conditions");
        CheckLength(request.NoticePeriod, 250, "Notice period");
        CheckLength(request.PaymentTerms, 250, "Payment terms");
        CheckLength(request.BillingFrequency, 100, "Billing frequency");
        CheckLength(request.PhysicalReference, 250, "Physical reference");
        CheckLength(request.StorageLocation, 250, "Storage location");
        CheckLength(request.Notes, 2000, "Notes");
        if (!await db.Clients.AnyAsync(c => c.Id == request.ClientId, ct))
            throw new ValidationException("Business partner not found.");
        var reference = request.Reference.Trim();
        if (await db.ExpressContracts.AnyAsync(c => c.Reference == reference && c.Id != id, ct))
            throw new ConflictException("This contract reference already exists.");
        var entity = id is null ? new ExpressContract() : await Query().FirstOrDefaultAsync(c => c.Id == id, ct)
            ?? throw new NotFoundException("Contract not found.");
        if (entity.Rates.Count > 0 && (entity.ClientId != request.ClientId || entity.ServiceType != request.ServiceType))
            throw new ConflictException("The partner and service cannot be changed after pricing has been assigned.");
        entity.Reference = reference;
        entity.ClientId = request.ClientId;
        entity.ServiceType = request.ServiceType;
        entity.AgreementType = request.AgreementType.Trim();
        entity.Title = request.Title.Trim();
        entity.ContractDate = request.ContractDate;
        entity.StartDate = request.StartDate;
        entity.EndDate = request.EndDate;
        entity.RenewalConditions = Clean(request.RenewalConditions);
        entity.NoticePeriod = Clean(request.NoticePeriod);
        entity.PaymentTerms = Clean(request.PaymentTerms);
        entity.BillingFrequency = Clean(request.BillingFrequency);
        entity.Status = request.Status;
        entity.PhysicalReference = Clean(request.PhysicalReference);
        entity.StorageLocation = Clean(request.StorageLocation);
        entity.Notes = Clean(request.Notes);
        if (id is null) db.ExpressContracts.Add(entity);

        try
        {
            await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                await using var transaction = await db.Database.BeginTransactionAsync(ct);
                await db.SaveChangesAsync(ct);
                Audit(entity.Id, id is null ? PricingAuditAction.Created : PricingAuditAction.Updated, $"Contract {reference} {(id is null ? "created" : "updated")}.", user);
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            });
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("The contract was changed by another user. Refresh and try again.");
        }
        return ToResponse(await Query().FirstAsync(c => c.Id == entity.Id, ct));
    }

    public async Task<ExpressContractResponse> AddAmendmentAsync(int id, AddExpressAmendmentRequest request, CurrentUser user, CancellationToken ct)
    {
        var contract = await Query().FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException("Contract not found.");
        ValidateService(contract.ServiceType);
        Required(request.Reference, 100, "Amendment reference");
        Required(request.Description, 2000, "Description");
        CheckLength(request.PhysicalReference, 250, "Physical reference");
        if (request.EffectiveDate == default) throw new ValidationException("Effective date is required.");
        if (contract.Amendments.Any(a => a.Reference == request.Reference.Trim()))
            throw new ConflictException("This amendment reference already exists on the contract.");
        contract.Amendments.Add(new ExpressContractAmendment { Reference = request.Reference.Trim(), Description = request.Description.Trim(),
            EffectiveDate = request.EffectiveDate, SignedDate = request.SignedDate, PhysicalReference = Clean(request.PhysicalReference) });
        Audit(id, PricingAuditAction.Updated, $"Amendment {request.Reference.Trim()} added to contract {contract.Reference}.", user);
        await db.SaveChangesAsync(ct);
        return ToResponse(contract);
    }

    public async Task<ExpressContractResponse> AddRateAsync(int id, AddExpressRateRequest request, CurrentUser user, CancellationToken ct)
    {
        var contract = await Query().FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException("Contract not found.");
        ValidateService(contract.ServiceType);
        if (request.EffectiveFrom == default || request.EffectiveTo < request.EffectiveFrom)
            throw new ValidationException("A valid effective date range is required.");
        if (contract.Rates.Any(r => (r.EffectiveTo is null || r.EffectiveTo >= request.EffectiveFrom) &&
                                    (request.EffectiveTo is null || r.EffectiveFrom <= request.EffectiveTo)))
            throw new ConflictException("Pricing periods on a contract must not overlap.");
        var snapshot = await pricing.PrepareAsync(contract, request, ct);
        var profile = snapshot.Profile;
        contract.Rates.Add(new ExpressContractRate { PricingProfileId = request.PricingProfileId, PricingProfileVersion = request.PricingProfileId is null ? null : profile.Version,
            EffectiveFrom = request.EffectiveFrom, EffectiveTo = request.EffectiveTo,
            ProfileSnapshotJson = JsonSerializer.Serialize(profile, JsonOptions),
            CalculationSnapshotJson = JsonSerializer.Serialize(snapshot, ExpressContractPricingService.JsonOptions),
            PricingSource = request.PricingProfileId is null ? "Custom" : "SoFlottProfile",
            ApprovedByUserId = user.UserId, ApprovedAt = clock.GetUtcNow() });
        Audit(id, PricingAuditAction.Updated, $"{(request.PricingProfileId is null ? "Custom pricing" : "Pricing profile")} {profile.Name} assigned to contract {contract.Reference}.", user);
        await SaveRateChangeAsync(contract, ct);
        return ToResponse(contract);
    }

    public async Task<ExpressContractResponse> CloseRateAsync(int id, int rateId, CloseExpressRateRequest request, CurrentUser user, CancellationToken ct)
    {
        var contract = await Query().FirstOrDefaultAsync(c => c.Id == id, ct) ?? throw new NotFoundException("Contract not found.");
        ValidateService(contract.ServiceType);
        var rate = contract.Rates.FirstOrDefault(r => r.Id == rateId) ?? throw new NotFoundException("Contract pricing period not found.");
        var today = DateOnly.FromDateTime(BusinessTime.ToLocal(clock.GetUtcNow()).DateTime);
        if (rate.EffectiveTo is not null) throw new ConflictException("Only an open-ended pricing period can be closed.");
        if (request.EffectiveTo < rate.EffectiveFrom || request.EffectiveTo < today)
            throw new ValidationException("The end date must not be before the start date or today.");
        rate.EffectiveTo = request.EffectiveTo;
        Audit(id, PricingAuditAction.Updated, $"Pricing period on contract {contract.Reference} ends {request.EffectiveTo:yyyy-MM-dd}.", user);
        await SaveRateChangeAsync(contract, ct);
        return ToResponse(contract);
    }

    private async Task SaveRateChangeAsync(ExpressContract contract, CancellationToken ct)
    {
        db.Entry(contract).Property(c => c.UpdatedAt).IsModified = true;
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("The contract was changed by another user. Refresh and try again.");
        }
    }

    private IQueryable<ExpressContract> Query() => db.ExpressContracts.Include(c => c.Client).Include(c => c.Amendments).Include(c => c.Rates);
    private void Audit(int id, PricingAuditAction action, string summary, CurrentUser user) =>
        db.PricingAuditEntries.Add(new PricingAuditEntry { EntityType = nameof(ExpressContract), EntityId = id, Action = action, Summary = summary, UserId = user.UserId });
    private static void ValidateService(ServiceType service)
    {
        if (service is not (ServiceType.ContractedRoute or ServiceType.Subcontracting))
            throw new ValidationException("Contracts are only available for contracted routes and subcontracting. Use the order booking workflow for B2B deliveries.");
    }
    private static void Required(string? value, int max, string field)
    {
        if (string.IsNullOrWhiteSpace(value)) throw new ValidationException($"{field} is required.");
        CheckLength(value, max, field);
    }
    private static void CheckLength(string? value, int max, string field)
    {
        if (value?.Length > max) throw new ValidationException($"{field} must be at most {max} characters.");
    }
    private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static ExpressContractResponse ToResponse(ExpressContract c) => new(
        c.Id, c.Reference, c.ClientId, c.Client.CompanyName, c.ServiceType, c.AgreementType, c.Title,
        c.ContractDate, c.StartDate, c.EndDate, c.RenewalConditions, c.NoticePeriod, c.PaymentTerms,
        c.BillingFrequency, c.Status, c.PhysicalReference, c.StorageLocation, c.Notes,
        c.Amendments.OrderBy(a => a.EffectiveDate).Select(a => new ExpressAmendmentResponse(a.Id, a.Reference, a.Description, a.EffectiveDate, a.SignedDate, a.PhysicalReference)).ToList(),
        c.Rates.OrderBy(r => r.EffectiveFrom).Select(r => new ExpressRateResponse(r.Id, r.PricingProfileId, r.PricingProfileVersion,
            r.EffectiveFrom, r.EffectiveTo, JsonSerializer.Deserialize<PricingProfileResponse>(r.ProfileSnapshotJson, JsonOptions)
            ?? throw new InvalidOperationException("Stored contract pricing could not be read."),
            r.ReviewInputJson is null ? null : JsonSerializer.Deserialize<PricingQuantities>(r.ReviewInputJson, ExpressContractPricingService.JsonOptions),
            r.ReviewResultJson is null ? null : JsonSerializer.Deserialize<PricingResult>(r.ReviewResultJson, ExpressContractPricingService.JsonOptions),
            r.PricingSource, r.ApprovalReason, r.ApprovedByUserId, r.ApprovedAt, r.CalculationSnapshotJson is not null)).ToList());
}

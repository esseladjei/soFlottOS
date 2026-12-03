using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Domain.Entities.Pricing;
using soFlottOS.Api.Services.Pricing;
using ValidationException = soFlottOS.Api.Common.ValidationException;

namespace soFlottOS.Api.Services;

public sealed record SaveDigitalContractRequest(
    [property: Required, StringLength(100)] string Reference,
    [property: Required, StringLength(250)] string Title,
    [property: Required] string ContractType, ServiceType ServiceType, int ClientId,
    int? IntermediaryId, int? EndClientId, int? OpportunityId, int? FrameworkId,
    DateOnly? ContractDate, DateOnly StartDate, DateOnly? EndDate,
    [property: StringLength(1000)] string? RenewalTerms,
    [property: StringLength(250)] string? NoticePeriod,
    [property: StringLength(250)] string? PaymentTerms,
    [property: Required] string BillingMethod,
    [property: Required, StringLength(3, MinimumLength = 3)] string Currency,
    [property: Range(0, 999999999999999d)] decimal? ContractValue,
    [property: StringLength(4000)] string? ScopeSummary,
    [property: Required] string Status,
    [property: StringLength(500)] string? DocumentReference);

public sealed record AssignDigitalRateRequest(int PricingProfileId, DateOnly EffectiveFrom, DateOnly? EffectiveTo);
public sealed record CloseDigitalRateRequest(DateOnly EffectiveTo);
public sealed record DigitalRateResponse(int Id, int PricingProfileId, int PricingProfileVersion, DateOnly EffectiveFrom,
    DateOnly? EffectiveTo, JsonElement Snapshot, int ApprovedByUserId, DateTimeOffset ApprovedAt);
public sealed record DigitalContractResponse(int Id, string Reference, string Title, string ContractType, ServiceType ServiceType,
    int ClientId, string ClientName, int? IntermediaryId, int? EndClientId, int? OpportunityId, int? FrameworkId,
    DateOnly? ContractDate, DateOnly StartDate, DateOnly? EndDate, string? RenewalTerms, string? NoticePeriod,
    string? PaymentTerms, string BillingMethod, string Currency, decimal? ContractValue, string? ScopeSummary,
    string Status, string? DocumentReference, IReadOnlyList<DigitalRateResponse> Rates);

public sealed class DigitalContractService(AppDbContext db, IPricingProfileService profiles, TimeProvider clock)
{
    private static readonly string[] Types = ["ITServicesAgreement", "FrameworkAgreement", "StatementOfWork", "Assignment",
        "SubcontractorAgreement", "NDA", "DataProcessingAgreement", "MaintenanceSupport", "Amendment"];
    private static readonly string[] BillingMethods = ["TimeAndMaterials", "FixedPrice", "MonthlyRetainer", "SupportMaintenance"];
    private static readonly string[] Statuses = ["Draft", "PendingSignature", "Active", "Suspended", "Expired", "Terminated"];

    public async Task<IReadOnlyList<DigitalContractResponse>> List(CancellationToken ct) =>
        (await Query().AsNoTracking().OrderBy(x => x.Reference).ToListAsync(ct)).Select(Response).ToList();

    public async Task<DigitalContractResponse> Save(int? id, SaveDigitalContractRequest r, CurrentUser user, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(r.Reference) || string.IsNullOrWhiteSpace(r.Title) || !Types.Contains(r.ContractType) ||
            !BillingMethods.Contains(r.BillingMethod) || !Statuses.Contains(r.Status))
            throw new ValidationException("Enter a reference, title, valid contract type, billing method and status.");
        if (!Enum.IsDefined(r.ServiceType) || r.ServiceType.BusinessUnit() != BusinessUnit.Digital)
            throw new ValidationException("Choose a Digital service.");
        if (r.StartDate == default || r.EndDate < r.StartDate)
            throw new ValidationException("Enter a valid contract date range.");
        if (r.Currency is null || r.Currency.Length != 3 || !r.Currency.All(char.IsAsciiLetter))
            throw new ValidationException("Enter a three-letter currency code.");
        var savedId = 0;
        try
        {
            var attempt = 0;
            await db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                if (attempt++ > 0) db.ChangeTracker.Clear();
                await using var transaction = await db.Database.BeginTransactionAsync(ct);

                foreach (var partner in new int?[] { r.ClientId, r.IntermediaryId, r.EndClientId }.Where(x => x.HasValue).Distinct())
                    if (!await db.Clients.AnyAsync(x => x.Id == partner, ct)) throw new ValidationException("Business partner not found.");
                if (r.OpportunityId is { } opportunity && !await db.DigitalOpportunities.AnyAsync(x => x.Id == opportunity, ct))
                    throw new ValidationException("Opportunity not found.");
                if (r.FrameworkId is { } framework && (framework == id || !await db.DigitalContracts.AnyAsync(x =>
                        x.Id == framework && x.ContractType == "FrameworkAgreement" && x.ClientId == r.ClientId && x.FrameworkId == null, ct)))
                    throw new ValidationException("Choose a framework agreement for the same contracting party.");
                if (await db.DigitalContracts.AnyAsync(x => x.Reference == r.Reference.Trim() && x.Id != id, ct))
                    throw new ConflictException("This contract reference already exists.");
                var entity = id is null ? new DigitalContract() : await Query().FirstOrDefaultAsync(x => x.Id == id, ct)
                    ?? throw new NotFoundException("Contract not found.");
                if (entity.Rates.Count > 0 && (entity.ClientId != r.ClientId || entity.ServiceType != r.ServiceType || entity.Currency != r.Currency.ToUpperInvariant()))
                    throw new ConflictException("The contracting party, service and currency cannot change after pricing is assigned.");
                if (entity.Rates.Any(x => x.EffectiveFrom < r.StartDate ||
                    (r.EndDate is not null && (x.EffectiveTo is null || x.EffectiveTo > r.EndDate))))
                    throw new ConflictException("The contract dates must cover all assigned pricing periods.");
                if (id is not null && entity.ContractType == "FrameworkAgreement" &&
                    (r.ContractType != "FrameworkAgreement" || r.ClientId != entity.ClientId || r.FrameworkId != null) &&
                    await db.DigitalContracts.AnyAsync(x => x.FrameworkId == id, ct))
                    throw new ConflictException("This framework has linked agreements and cannot be changed in that way.");
                entity.Reference = r.Reference.Trim(); entity.Title = r.Title.Trim(); entity.ContractType = r.ContractType;
                entity.ServiceType = r.ServiceType; entity.ClientId = r.ClientId; entity.IntermediaryId = r.IntermediaryId;
                entity.EndClientId = r.EndClientId; entity.OpportunityId = r.OpportunityId; entity.FrameworkId = r.FrameworkId;
                entity.ContractDate = r.ContractDate; entity.StartDate = r.StartDate; entity.EndDate = r.EndDate;
                entity.RenewalTerms = r.RenewalTerms; entity.NoticePeriod = r.NoticePeriod; entity.PaymentTerms = r.PaymentTerms;
                entity.BillingMethod = r.BillingMethod; entity.Currency = r.Currency.ToUpperInvariant(); entity.ContractValue = r.ContractValue;
                entity.ScopeSummary = r.ScopeSummary; entity.Status = r.Status; entity.DocumentReference = r.DocumentReference;
                if (id is null) db.DigitalContracts.Add(entity);
                await db.SaveChangesAsync(ct);
                db.PricingAuditEntries.Add(new PricingAuditEntry { EntityType = nameof(DigitalContract), EntityId = entity.Id,
                    Action = id is null ? PricingAuditAction.Created : PricingAuditAction.Updated, Summary = $"Digital contract {entity.Reference} saved.", UserId = user.UserId });
                await db.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
                savedId = entity.Id;
            });
        }
        catch (DbUpdateConcurrencyException) { throw new ConflictException("The contract changed. Refresh and try again."); }
        return Response(await Query().AsNoTracking().FirstAsync(x => x.Id == savedId, ct));
    }

    public async Task<DigitalContractResponse> AssignRate(int id, AssignDigitalRateRequest r, CurrentUser user, CancellationToken ct)
    {
        var contract = await Query().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Contract not found.");
        if (r.EffectiveFrom == default || r.EffectiveTo < r.EffectiveFrom || r.EffectiveFrom < contract.StartDate ||
            (contract.EndDate is not null && (r.EffectiveTo is null || r.EffectiveTo > contract.EndDate)))
            throw new ValidationException("Pricing dates must be within the contract dates.");
        if (contract.Rates.Any(x => (x.EffectiveTo is null || x.EffectiveTo >= r.EffectiveFrom) &&
                                    (r.EffectiveTo is null || x.EffectiveFrom <= r.EffectiveTo)))
            throw new ConflictException("Pricing periods cannot overlap.");
        var profile = await profiles.ResolveAsync(contract.ServiceType, contract.ClientId, r.PricingProfileId, r.EffectiveFrom, ct)
            ?? throw new ValidationException("The pricing profile is not active on the start date.");
        if (profile.BusinessUnit != BusinessUnit.Digital || (profile.ServiceType is not null && profile.ServiceType != contract.ServiceType) ||
            (profile.ClientId is not null && profile.ClientId != contract.ClientId) || profile.Currency != contract.Currency ||
            (profile.EffectiveTo is not null && (r.EffectiveTo is null || r.EffectiveTo > profile.EffectiveTo)))
            throw new ValidationException("Choose a profile for this Digital service, contracting party, currency and period.");
        var snapshot = ContractPricingSnapshot.Capture(profile);
        contract.Rates.Add(new DigitalContractRate { PricingProfileId = profile.Id, PricingProfileVersion = profile.Version,
            EffectiveFrom = r.EffectiveFrom, EffectiveTo = r.EffectiveTo, SnapshotJson = JsonSerializer.Serialize(snapshot, ExpressContractPricingService.JsonOptions),
            ApprovedByUserId = user.UserId, ApprovedAt = clock.GetUtcNow() });
        db.Entry(contract).Property(x => x.UpdatedAt).IsModified = true;
        db.PricingAuditEntries.Add(new PricingAuditEntry { EntityType = nameof(DigitalContract), EntityId = id,
            Action = PricingAuditAction.Updated, Summary = $"Pricing profile {profile.Name} assigned to contract {contract.Reference}.", UserId = user.UserId });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new ConflictException("The contract changed. Refresh and try again."); }
        return Response(contract);
    }

    public async Task<DigitalContractResponse> CloseRate(int id, int rateId, CloseDigitalRateRequest r, CurrentUser user, CancellationToken ct)
    {
        var contract = await Query().FirstOrDefaultAsync(x => x.Id == id, ct) ?? throw new NotFoundException("Contract not found.");
        var rate = contract.Rates.FirstOrDefault(x => x.Id == rateId) ?? throw new NotFoundException("Pricing period not found.");
        if (rate.EffectiveTo is not null) throw new ConflictException("Only an open-ended pricing period can be closed.");
        var today = DateOnly.FromDateTime(BusinessTime.ToLocal(clock.GetUtcNow()).DateTime);
        if (r.EffectiveTo < rate.EffectiveFrom || r.EffectiveTo < today)
            throw new ValidationException("The end date must not be before the start date or today.");
        rate.EffectiveTo = r.EffectiveTo;
        db.Entry(contract).Property(x => x.UpdatedAt).IsModified = true;
        db.PricingAuditEntries.Add(new PricingAuditEntry { EntityType = nameof(DigitalContract), EntityId = id,
            Action = PricingAuditAction.Updated, Summary = $"Pricing period on contract {contract.Reference} ends {r.EffectiveTo:yyyy-MM-dd}.", UserId = user.UserId });
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateConcurrencyException) { throw new ConflictException("The contract changed. Refresh and try again."); }
        return Response(contract);
    }

    private IQueryable<DigitalContract> Query() => db.DigitalContracts.Include(x => x.Client).Include(x => x.Rates);
    private static DigitalContractResponse Response(DigitalContract c) => new(c.Id, c.Reference, c.Title, c.ContractType, c.ServiceType,
        c.ClientId, c.Client.CompanyName, c.IntermediaryId, c.EndClientId, c.OpportunityId, c.FrameworkId, c.ContractDate, c.StartDate, c.EndDate,
        c.RenewalTerms, c.NoticePeriod, c.PaymentTerms, c.BillingMethod, c.Currency, c.ContractValue, c.ScopeSummary, c.Status, c.DocumentReference,
        c.Rates.OrderBy(x => x.EffectiveFrom).Select(x => new DigitalRateResponse(x.Id, x.PricingProfileId, x.PricingProfileVersion,
            x.EffectiveFrom, x.EffectiveTo, JsonSerializer.Deserialize<JsonElement>(x.SnapshotJson), x.ApprovedByUserId, x.ApprovedAt)).ToList());
}

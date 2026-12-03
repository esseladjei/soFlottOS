using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Domain.Entities.Pricing;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services.Pricing;

namespace soFlottOS.Api.Services;

public sealed class ExpressContractPricingService(AppDbContext db, IPricingProfileService profiles, PricingOptions options)
{
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    internal async Task<ContractPricingSnapshot> PrepareAsync(ExpressContract contract, AddExpressRateRequest request, CancellationToken ct)
    {
        if (contract.ServiceType is not (ServiceType.ContractedRoute or ServiceType.Subcontracting))
            throw new ValidationException("Contract pricing is available only for contracted routes and subcontracting.");
        if (request.EffectiveFrom == default || request.EffectiveTo < request.EffectiveFrom)
            throw new ValidationException("A valid effective date range is required.");
        if ((request.PricingProfileId is null) == (request.CustomPricing is null))
            throw new ValidationException("Choose either a pricing profile or custom agreed prices, not both.");
        PricingProfile profile;
        if (request.PricingProfileId is { } id)
        {
            profile = await profiles.ResolveAsync(contract.ServiceType, contract.ClientId, id, request.EffectiveFrom, ct)
                      ?? throw new ValidationException("The selected pricing profile is not active on the effective start date.");
            if (profile.BusinessUnit != BusinessUnit.Express ||
                (profile.ServiceType is not null && profile.ServiceType != contract.ServiceType) ||
                (profile.ClientId is not null && profile.ClientId != contract.ClientId))
                throw new ValidationException("Choose a pricing profile for this service and partner.");
            if (profile.EffectiveTo is not null && (request.EffectiveTo is null || request.EffectiveTo > profile.EffectiveTo))
                throw new ValidationException("The assigned dates must be within the pricing profile's effective dates.");
        }
        else
        {
            var custom = request.CustomPricing!;
            if (string.IsNullOrWhiteSpace(custom.Name) || custom.Name.Length > 250)
                throw new ValidationException("Custom pricing needs a name of at most 250 characters.");
            if (custom.Conditions?.Length > 2000)
                throw new ValidationException("Pricing conditions must be at most 2000 characters.");
            if (custom.Rates is null || custom.Rates.Count is < 1 or > 100 ||
                custom.Rates.Any(r => r is null || string.IsNullOrWhiteSpace(r.Label) || r.Label.Length > 250 ||
                    !Enum.IsDefined(r.Unit) || r.Rate < 0 || r.Rate > 1_000_000_000m || r.IncludedQuantity < 0 ||
                    r.IncludedQuantity > 1_000_000_000m || (r.Unit == PricingUnit.Fixed && r.IncludedQuantity != 0)) ||
                !custom.Rates.Any(r => r.Rate > 0))
                throw new ValidationException("Enter 1 to 100 labelled rates with valid units and non-negative amounts. At least one rate must be positive.");
            profile = new PricingProfile { Name = custom.Name.Trim(), Description = custom.Conditions?.Trim(),
                BusinessUnit = BusinessUnit.Express, ServiceType = contract.ServiceType, ClientId = contract.ClientId,
                Strategy = PricingStrategyType.RateCard, Currency = "EUR" };
            foreach (var (rate, index) in custom.Rates.Select((rate, index) => (rate, index)))
                profile.Rates.Add(new PricingProfileRate { Label = rate.Label.Trim(), Unit = rate.Unit, Rate = rate.Rate,
                    IncludedQuantity = rate.IncludedQuantity, SortOrder = index });
            if (custom.CostProfileId is { } costId)
            {
                profile.CostProfile = await db.CostProfiles.AsNoTracking().Include(c => c.VehicleProfile)
                    .Include(c => c.LabourProfile).Include(c => c.Items).ThenInclude(i => i.CostItem)
                    .FirstOrDefaultAsync(c => c.Id == costId && c.IsActive && c.BusinessUnit == BusinessUnit.Express, ct)
                    ?? throw new ValidationException("Choose an active Express cost profile.");
                profile.CostProfileId = costId;
            }
        }
        return ContractPricingSnapshot.Capture(profile);
    }

    public async Task<PricingResult> ReviewAsync(int contractId, ReviewExpressRateRequest request, CancellationToken ct)
    {
        var contract = await GetContractAsync(contractId, ct);
        var snapshot = await PrepareAsync(contract, request.Pricing, ct);
        return Calculate(contract, snapshot, request.Quantities, request.Pricing.EffectiveFrom, request.Pricing.PricingProfileId);
    }

    public async Task<ExpressContractCalculationResponse> CalculateAsync(int contractId, CalculateExpressContractRequest request, CancellationToken ct)
    {
        var contract = await GetContractAsync(contractId, ct);
        if (request.ServiceDate == default)
            throw new ValidationException("Service date is required.");
        var rate = await db.ExpressContractRates.AsNoTracking().SingleOrDefaultAsync(r => r.ExpressContractId == contractId &&
            r.EffectiveFrom <= request.ServiceDate && (r.EffectiveTo == null || r.EffectiveTo >= request.ServiceDate), ct)
            ?? throw new ValidationException("No agreed pricing covers this service date.");
        // Never reconstruct missing historical costs from today's reusable profile.
        if (rate.CalculationSnapshotJson is null)
            throw new ConflictException("This older pricing period has no frozen calculation configuration. Its recorded prices remain unchanged; add a new pricing period to enable calculations.");
        var snapshot = JsonSerializer.Deserialize<ContractPricingSnapshot>(rate.CalculationSnapshotJson, JsonOptions)
                       ?? throw new InvalidOperationException("Stored contract pricing could not be read.");
        return new(rate.Id, Calculate(contract, snapshot, request.Quantities, request.ServiceDate, rate.PricingProfileId));
    }

    private PricingResult Calculate(ExpressContract contract, ContractPricingSnapshot snapshot, PricingQuantities quantities, DateOnly date, int? profileId)
    {
        if (quantities is null)
            throw new ValidationException("Enter the work quantities.");
        var values = new[] { quantities.Kilometres, quantities.Hours, quantities.Days, quantities.Deliveries,
            quantities.Stops, quantities.Parcels, quantities.Routes, quantities.Projects, quantities.Months };
        if (values.Any(q => q < 0 || q > 1_000_000_000m))
            throw new ValidationException("Quantities must be between zero and one billion.");
        var treatment = TaxTreatmentResolver.Resolve(contract.Client);
        var warnings = TaxTreatmentResolver.Warnings(contract.Client, treatment).ToList();
        if (snapshot.Costs is null)
            warnings.Add("No cost profile is assigned. Profit and margin are not a reliable profitability assessment.");
        var result = PricingCalculator.Calculate(new PricingRequest(contract.ServiceType, contract.ClientId, quantities, PricingProfileId: profileId),
            snapshot.ToProfile(), treatment, options.VatRate, date, warnings);
        warnings = result.Warnings.ToList();
        if (result.ExpectedProfit < 0)
            warnings.Add("The estimated costs exceed the agreed price. This work would make a loss.");
        if (snapshot.Costs is not null && result.TotalEstimatedCost <= 0)
            warnings.Add("No costs were calculated for these quantities. Check the cost configuration and work quantities.");
        return result with { PricingProfileId = profileId, PricingProfileVersion = profileId is null ? null : snapshot.Profile.Version,
            Warnings = warnings, Status = result.Status == CalculationStatus.Error ? CalculationStatus.Error :
                warnings.Count > 0 ? CalculationStatus.Warning : CalculationStatus.Ok };
    }

    private async Task<ExpressContract> GetContractAsync(int id, CancellationToken ct) =>
        await db.ExpressContracts.AsNoTracking().Include(c => c.Client).FirstOrDefaultAsync(c => c.Id == id, ct)
        ?? throw new NotFoundException("Contract not found.");
}

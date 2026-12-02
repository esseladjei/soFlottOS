using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using soFlottOS.Api.Common;
using soFlottOS.Api.Data;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services.Pricing;

namespace soFlottOS.Api.Services;

public sealed class ExpressRateReviewService(AppDbContext db, IPricingProfileService profiles, PricingOptions options)
{
    internal static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<ExpressRateReviewResponse> ReviewAsync(int contractId, ReviewExpressRateRequest request, CancellationToken ct)
    {
        var contract = await db.ExpressContracts.AsNoTracking().Include(c => c.Client)
            .FirstOrDefaultAsync(c => c.Id == contractId, ct) ?? throw new NotFoundException("Contract not found.");
        return await ReviewAsync(contract, request, ct);
    }

    internal async Task<ExpressRateReviewResponse> ReviewAsync(ExpressContract contract, ReviewExpressRateRequest request, CancellationToken ct)
    {
        if (contract.ServiceType is not (ServiceType.ContractedRoute or ServiceType.Subcontracting))
            throw new ValidationException("Pricing reviews are available only for contracted routes and subcontracting.");
        if (request.EffectiveFrom == default || request.EffectiveTo < request.EffectiveFrom)
            throw new ValidationException("A valid effective date range is required.");
        if (request.PricingSource is not ("SoFlottProfile" or "CustomerProposed"))
            throw new ValidationException("Choose whether the price comes from soFlott or the partner.");
        var q = request.Quantities ?? throw new ValidationException("Enter the estimated work quantities.");
        if (new[] { q.Kilometres, q.Hours, q.Days, q.Deliveries, q.Stops, q.Parcels, q.Routes, q.Projects, q.Months }.Any(x => x < 0))
            throw new ValidationException("Estimated quantities cannot be negative.");
        if (!new[] { q.Kilometres, q.Hours, q.Days, q.Deliveries, q.Stops, q.Parcels, q.Routes, q.Projects, q.Months }.Any(x => x > 0))
            throw new ValidationException("Enter at least one estimated work quantity.");
        var profile = await profiles.ResolveAsync(contract.ServiceType, contract.ClientId, request.PricingProfileId, request.EffectiveFrom, ct)
                      ?? throw new ValidationException("The selected pricing profile is not active on the effective start date.");
        if (profile.BusinessUnit != BusinessUnit.Express ||
            (profile.ServiceType is not null && profile.ServiceType != contract.ServiceType) ||
            (profile.ClientId is not null && profile.ClientId != contract.ClientId))
            throw new ValidationException("Choose a pricing profile for this service and partner.");
        if (profile.EffectiveTo is not null && (request.EffectiveTo is null || request.EffectiveTo > profile.EffectiveTo))
            throw new ValidationException("The assigned dates must be within the pricing profile's effective dates.");
        var treatment = TaxTreatmentResolver.Resolve(contract.Client);
        var result = PricingCalculator.Calculate(new PricingRequest(contract.ServiceType, contract.ClientId, q, PricingProfileId: profile.Id),
            profile, treatment, options.VatRate, request.EffectiveFrom, TaxTreatmentResolver.Warnings(contract.Client, treatment));
        if (result.Status == CalculationStatus.Error)
            throw new ValidationException("Pricing configuration error: " + string.Join(" ", result.Errors));
        var requiresReason = result.TotalEstimatedCost <= 0 || result.ExpectedProfit < 0 || result.Warnings.Count > 0 ||
                             (profile.MinimumMarginPercent is { } minimum && result.ExpectedMarginPercent < minimum);
        var snapshot = await profiles.GetAsync(profile.Id, ct);
        var payload = JsonSerializer.Serialize(new { contract.Id, contract.ClientId, contract.ServiceType, request, snapshot, result }, JsonOptions);
        return new ExpressRateReviewResponse(result, Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(payload))), requiresReason);
    }
}

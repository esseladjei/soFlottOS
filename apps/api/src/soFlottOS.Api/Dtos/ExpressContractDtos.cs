using soFlottOS.Api.Domain;
using soFlottOS.Api.Dtos.Pricing;
using soFlottOS.Api.Services.Pricing;

namespace soFlottOS.Api.Dtos;

public sealed record SaveExpressContractRequest(
    string Reference, int ClientId, ServiceType ServiceType, string AgreementType, string Title,
    DateOnly? ContractDate, DateOnly StartDate, DateOnly? EndDate, string? RenewalConditions,
    string? NoticePeriod, string? PaymentTerms, string? BillingFrequency, string Status,
    string? PhysicalReference, string? StorageLocation, string? Notes);

public sealed record AddExpressAmendmentRequest(string Reference, string Description, DateOnly EffectiveDate, DateOnly? SignedDate, string? PhysicalReference);
public sealed record CustomExpressPricingRequest(string Name, IReadOnlyList<SavePricingRateRequest> Rates, int? CostProfileId = null, string? Conditions = null);
public sealed record AddExpressRateRequest(int? PricingProfileId, DateOnly EffectiveFrom, DateOnly? EffectiveTo,
    CustomExpressPricingRequest? CustomPricing = null);
public sealed record ReviewExpressRateRequest(AddExpressRateRequest Pricing, PricingQuantities Quantities);
public sealed record CalculateExpressContractRequest(DateOnly ServiceDate, PricingQuantities Quantities);
public sealed record ExpressContractCalculationResponse(int RateId, PricingResult Result);
public sealed record CloseExpressRateRequest(DateOnly EffectiveTo);
public sealed record ExpressAmendmentResponse(int Id, string Reference, string Description, DateOnly EffectiveDate, DateOnly? SignedDate, string? PhysicalReference);
public sealed record ExpressRateResponse(int Id, int? PricingProfileId, int? PricingProfileVersion, DateOnly EffectiveFrom, DateOnly? EffectiveTo, PricingProfileResponse Profile,
    PricingQuantities? ReviewQuantities, PricingResult? ReviewResult, string? PricingSource, string? ApprovalReason, int? ApprovedByUserId, DateTimeOffset? ApprovedAt,
    bool HasCalculationSnapshot);
public sealed record ExpressContractResponse(
    int Id, string Reference, int ClientId, string ClientName, ServiceType ServiceType, string AgreementType, string Title,
    DateOnly? ContractDate, DateOnly StartDate, DateOnly? EndDate, string? RenewalConditions,
    string? NoticePeriod, string? PaymentTerms, string? BillingFrequency, string Status,
    string? PhysicalReference, string? StorageLocation, string? Notes,
    IReadOnlyList<ExpressAmendmentResponse> Amendments, IReadOnlyList<ExpressRateResponse> Rates);

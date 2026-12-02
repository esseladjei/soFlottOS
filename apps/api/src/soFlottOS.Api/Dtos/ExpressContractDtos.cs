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
public sealed record ReviewExpressRateRequest(int PricingProfileId, DateOnly EffectiveFrom, DateOnly? EffectiveTo, PricingQuantities Quantities, string PricingSource);
public sealed record AddExpressRateRequest(int PricingProfileId, DateOnly EffectiveFrom, DateOnly? EffectiveTo, PricingQuantities Quantities, string PricingSource, string ReviewToken, string? ApprovalReason);
public sealed record ExpressRateReviewResponse(PricingResult Result, string ReviewToken, bool RequiresReason);
public sealed record CloseExpressRateRequest(DateOnly EffectiveTo);
public sealed record ExpressAmendmentResponse(int Id, string Reference, string Description, DateOnly EffectiveDate, DateOnly? SignedDate, string? PhysicalReference);
public sealed record ExpressRateResponse(int Id, int PricingProfileId, int PricingProfileVersion, DateOnly EffectiveFrom, DateOnly? EffectiveTo, PricingProfileResponse Profile,
    PricingQuantities? ReviewQuantities, PricingResult? ReviewResult, string? PricingSource, string? ApprovalReason, int? ApprovedByUserId, DateTimeOffset? ApprovedAt);
public sealed record ExpressContractResponse(
    int Id, string Reference, int ClientId, string ClientName, ServiceType ServiceType, string AgreementType, string Title,
    DateOnly? ContractDate, DateOnly StartDate, DateOnly? EndDate, string? RenewalConditions,
    string? NoticePeriod, string? PaymentTerms, string? BillingFrequency, string Status,
    string? PhysicalReference, string? StorageLocation, string? Notes,
    IReadOnlyList<ExpressAmendmentResponse> Amendments, IReadOnlyList<ExpressRateResponse> Rates);

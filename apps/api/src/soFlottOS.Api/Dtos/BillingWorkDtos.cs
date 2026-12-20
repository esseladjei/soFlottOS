using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Services.Pricing;

namespace soFlottOS.Api.Dtos;

public sealed record CreateBillableWorkRequest(
    int ClientId, ServiceType ServiceType, BillableWorkKind Kind, string Reference, string Description,
    DateOnly ServiceFrom, DateOnly ServiceTo, decimal Quantity, PricingUnit Unit, decimal? UnitPrice,
    int? ExpressContractId, int? DigitalContractId, string? Evidence, string? ManualReason,
    TaxTreatment? TaxTreatment, string? TaxEvidence, bool SelfBilling, PricingQuantities? ActualQuantities = null);

public sealed record BillingWorkActionRequest(string? Evidence, string? Reason, string? TaxEvidence);
public sealed record SelfBillingSettlementRequest(string Reference, decimal Amount, DateTimeOffset ReceivedAt, string Evidence);
public sealed record BillingWorkResponse(
    int Id, int ClientId, string ClientCompanyName, ServiceType ServiceType, BillableWorkKind Kind,
    string Reference, string Description, DateOnly ServiceFrom, DateOnly ServiceTo, decimal Quantity,
    PricingUnit Unit, decimal UnitPrice, decimal NetTotal, decimal VatRate, TaxTreatment TaxTreatment,
    string? TaxEvidence, object PricingSnapshot, int? ExpressContractId, int? DigitalContractId,
    string? Evidence, string? ManualReason, bool SelfBilling, BillableWorkStatus Status,
    int? InvoiceId, string? HoldReason, int? ApprovedByUserId, DateTimeOffset? ApprovedAt, string? ApprovalEvidence);

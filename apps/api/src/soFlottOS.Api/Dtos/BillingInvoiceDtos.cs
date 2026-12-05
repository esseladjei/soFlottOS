using soFlottOS.Api.Domain;

namespace soFlottOS.Api.Dtos;

public sealed record BillingIssuer(
    string CompanyName, string Street, string City, string PostalCode, string CountryCode,
    string? TaxNumber, string? VatId, string Email, string Phone, string? Iban, string? Bic,
    string? BankName, string? RegistrationCourt, string? RegistrationNumber, string? ManagingDirector);
public sealed record BillingSettingsResponse(int Version, BillingIssuer Issuer);
public sealed record UpdateBillingSettingsRequest(int Version, BillingIssuer Issuer);
public sealed record BillingBuyer(string CompanyName, string Street, string City, string PostalCode,
    string CountryCode, string? TaxIdNumber, string Email);
public sealed record CreateBillingInvoiceRequest(int[] WorkIds, int PaymentTermsDays, string? BuyerReference);
public sealed record PrepareBillingDraftsRequest(DateOnly Through, int PaymentTermsDays, string? BuyerReference = null);
public sealed record UpdateBuyerReferenceRequest(string BuyerReference);
public sealed record BillingPaymentRequest(decimal Amount, string Reference, DateTimeOffset PaidAt);
public sealed record BillingCreditRequest(string Reason);
public sealed record BillingLineResponse(int Id, string Description, decimal Quantity, PricingUnit Unit,
    decimal UnitPrice, decimal NetTotal, decimal VatRate, TaxTreatment TaxTreatment,
    DateOnly ServiceFrom, DateOnly ServiceTo, int? WorkId);
public sealed record BillingPaymentResponse(int Id, decimal Amount, string Reference, DateTimeOffset PaidAt);
public sealed record BillingInvoiceResponse(int Id, string? InvoiceNumber, int ClientId, string ClientCompanyName,
    ServiceType ServiceType, string Currency, InvoiceStatus Status, DateTimeOffset? IssuedAt, DateTimeOffset? DueDate,
    decimal NetTotal, decimal VatTotal, decimal GrossTotal, decimal PaidTotal, decimal Balance,
    IReadOnlyList<BillingLineResponse> Lines, IReadOnlyList<BillingPaymentResponse> Payments,
    BillingIssuer? Issuer, BillingBuyer? Buyer, string? BuyerReference, int PaymentTermsDays,
    int? CorrectionOfId, string? CorrectionReason, bool IsSharedBilling, bool PartyDetailsProvisional);

namespace soFlottOS.Api.Domain.Entities;

/// <summary>
/// Shared service invoice or preserved legacy order invoice.
/// Shared drafts reserve approved work; issuance assigns the number and freezes
/// party snapshots, selling-side lines and validated documents.
/// </summary>
public sealed class Invoice : BaseEntity
{
    public string? InvoiceNumber { get; set; }

    public int ClientId { get; set; }

    public Client Client { get; set; } = null!;

    /// <summary>Legacy order association; shared invoices instead reserve billable work.</summary>
    public int? OrderId { get; set; }

    public Order? Order { get; set; }

    public bool IsSharedBilling { get; set; }
    public string Currency { get; set; } = "EUR";
    public string? IssuerSnapshotJson { get; set; }
    public string? BuyerSnapshotJson { get; set; }
    public string? BuyerReference { get; set; }
    public int PaymentTermsDays { get; set; }
    public int? CorrectionOfId { get; set; }
    public Invoice? CorrectionOf { get; set; }
    public ICollection<Invoice> Corrections { get; } = new List<Invoice>();
    public string? CorrectionReason { get; set; }
    public ICollection<BillingLine> Lines { get; } = new List<BillingLine>();
    public ICollection<BillingPayment> Payments { get; } = new List<BillingPayment>();

    public decimal NetTotal { get; set; }

    /// <summary>VAT percentage used, stored so historic invoices stay correct if the rate changes.</summary>
    public decimal VatRate { get; set; }

    public decimal VatTotal { get; set; }

    public decimal GrossTotal { get; set; }

    /// <summary>Which service is billed; drives the code inside the invoice number.</summary>
    public ServiceType ServiceType { get; set; } = ServiceType.OnDemandDelivery;

    /// <summary>Why VAT is 19% or 0% - frozen so the invoice stays legally correct.</summary>
    public TaxTreatment TaxTreatment { get; set; } = TaxTreatment.StandardGermanVat;

    /// <summary>Mandatory legal note for 0% invoices (§13b / §3a UStG); null for standard VAT.</summary>
    public string? TaxNote { get; set; }

    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.BankTransfer;

    public InvoiceStatus Status { get; set; } = InvoiceStatus.Draft;

    public DateTimeOffset IssuedAt { get; set; } = DateTimeOffset.UtcNow;

    public DateTimeOffset DueDate { get; set; }

    public DateTimeOffset? PaidAt { get; set; }
}

namespace soFlottOS.Api.Domain.Entities;

public enum BillableWorkKind { Delivery = 1, Route, Assignment, Timesheet, Milestone, Recurring, Manual }
public enum BillableWorkStatus { Pending = 1, Approved, Held, Allocated, Settled }

public sealed class BillableWork : BaseEntity
{
    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public ServiceType ServiceType { get; set; }
    public BillableWorkKind Kind { get; set; }
    public string Reference { get; set; } = "";
    public string Description { get; set; } = "";
    public DateOnly ServiceFrom { get; set; }
    public DateOnly ServiceTo { get; set; }
    public decimal Quantity { get; set; }
    public PricingUnit Unit { get; set; }
    public decimal UnitPrice { get; set; }
    public TaxTreatment TaxTreatment { get; set; }
    public decimal VatRate { get; set; }
    public string? TaxEvidence { get; set; }
    public string PricingSnapshot { get; set; } = "";
    public int? ExpressContractId { get; set; }
    public int? DigitalContractId { get; set; }
    public string? Evidence { get; set; }
    public string? ApprovalEvidence { get; set; }
    public string? ManualReason { get; set; }
    public bool SelfBilling { get; set; }
    public BillableWorkStatus Status { get; set; } = BillableWorkStatus.Pending;
    public string? HoldReason { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    public int? InvoiceId { get; set; }
    public Invoice? Invoice { get; set; }
}

public sealed class BillingLine : BaseEntity
{
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public int? WorkId { get; set; }
    public string Description { get; set; } = "";
    public decimal Quantity { get; set; }
    public PricingUnit Unit { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal NetTotal { get; set; }
    public decimal VatRate { get; set; }
    public TaxTreatment TaxTreatment { get; set; }
    public DateOnly ServiceFrom { get; set; }
    public DateOnly ServiceTo { get; set; }
}

public sealed class BillingPayment : BaseEntity
{
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public decimal Amount { get; set; }
    public string Reference { get; set; } = "";
    public DateTimeOffset PaidAt { get; set; }
}

public sealed class BillingSettings : BaseEntity
{
    public int Version { get; set; }
    public string SnapshotJson { get; set; } = "";
}

public sealed class BillingNumberCounter
{
    public int Year { get; set; }
    public int NextValue { get; set; }
}

public sealed class BillingArtifact : BaseEntity
{
    public int InvoiceId { get; set; }
    public Invoice Invoice { get; set; } = null!;
    public string Format { get; set; } = "";
    public byte[] Content { get; set; } = [];
    public string Sha256 { get; set; } = "";
    public string ValidationReport { get; set; } = "";
}

public sealed class SelfBillingSettlement : BaseEntity
{
    public int WorkId { get; set; }
    public BillableWork Work { get; set; } = null!;
    public string Reference { get; set; } = "";
    public decimal Amount { get; set; }
    public DateTimeOffset ReceivedAt { get; set; }
    public string Evidence { get; set; } = "";
}

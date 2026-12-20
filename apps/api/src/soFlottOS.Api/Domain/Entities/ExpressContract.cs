namespace soFlottOS.Api.Domain.Entities;

public sealed class ExpressContract : BaseEntity
{
    public string Reference { get; set; } = "";
    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public ServiceType ServiceType { get; set; }
    public string AgreementType { get; set; } = "";
    public string Title { get; set; } = "";
    public DateOnly? ContractDate { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? RenewalConditions { get; set; }
    public string? NoticePeriod { get; set; }
    public string? PaymentTerms { get; set; }
    public string? BillingFrequency { get; set; }
    public string Status { get; set; } = "Draft";
    public string? PhysicalReference { get; set; }
    public string? StorageLocation { get; set; }
    public string? Notes { get; set; }
    public ICollection<ExpressContractAmendment> Amendments { get; } = new List<ExpressContractAmendment>();
    public ICollection<ExpressContractRate> Rates { get; } = new List<ExpressContractRate>();
}

public sealed class ExpressContractAmendment : BaseEntity
{
    public int ExpressContractId { get; set; }
    public ExpressContract Contract { get; set; } = null!;
    public string Reference { get; set; } = "";
    public string Description { get; set; } = "";
    public DateOnly EffectiveDate { get; set; }
    public DateOnly? SignedDate { get; set; }
    public string? PhysicalReference { get; set; }
}

public sealed class ExpressContractRate : BaseEntity
{
    public int ExpressContractId { get; set; }
    public ExpressContract Contract { get; set; } = null!;
    public int? PricingProfileId { get; set; }
    public int? PricingProfileVersion { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string ProfileSnapshotJson { get; set; } = "";
    public string? CalculationSnapshotJson { get; set; }
    public string? ReviewInputJson { get; set; }
    public string? ReviewResultJson { get; set; }
    public string? PricingSource { get; set; }
    public string? ApprovalReason { get; set; }
    public int? ApprovedByUserId { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
}

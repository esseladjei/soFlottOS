namespace soFlottOS.Api.Domain.Entities;

public sealed class DigitalContract : BaseEntity
{
    public string Reference { get; set; } = "";
    public string Title { get; set; } = "";
    public string ContractType { get; set; } = "";
    public ServiceType ServiceType { get; set; }
    public int ClientId { get; set; }
    public Client Client { get; set; } = null!;
    public int? IntermediaryId { get; set; }
    public int? EndClientId { get; set; }
    public int? OpportunityId { get; set; }
    public int? FrameworkId { get; set; }
    public DigitalContract? Framework { get; set; }
    public DateOnly? ContractDate { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? RenewalTerms { get; set; }
    public string? NoticePeriod { get; set; }
    public string? PaymentTerms { get; set; }
    public string BillingMethod { get; set; } = "";
    public string Currency { get; set; } = "";
    public decimal? ContractValue { get; set; }
    public string? ScopeSummary { get; set; }
    public string Status { get; set; } = "";
    public string? DocumentReference { get; set; }
    public ICollection<DigitalContractRate> Rates { get; } = new List<DigitalContractRate>();
}

public sealed class DigitalContractRate : BaseEntity
{
    public int DigitalContractId { get; set; }
    public DigitalContract Contract { get; set; } = null!;
    public int PricingProfileId { get; set; }
    public int PricingProfileVersion { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public string SnapshotJson { get; set; } = "";
    public int ApprovedByUserId { get; set; }
    public DateTimeOffset ApprovedAt { get; set; }
}

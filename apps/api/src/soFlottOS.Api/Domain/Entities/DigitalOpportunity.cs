using System.Text.Json.Serialization;

namespace soFlottOS.Api.Domain.Entities;

public enum DigitalOpportunitySource
{
    DirectProspecting = 1, DirectInbound, Referral, Agency, ConsultancyPartnership,
    SystemsIntegrator, Tender, ExistingCustomer, Other
}

public enum DigitalOpportunityStatus
{
    New = 1, Researching, Qualified, ProposalPreparation, ProposalSubmitted,
    Negotiation, Won, Lost, OnHold
}

public sealed class DigitalOpportunity : BaseEntity
{
    public string Reference { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string ServiceCategory { get; set; } = string.Empty;
    public DigitalOpportunitySource Source { get; set; }
    public int? ClientId { get; set; }
    public Client? Client { get; set; }
    public int? IntermediaryId { get; set; }
    public Client? Intermediary { get; set; }
    public int? EndClientId { get; set; }
    public Client? EndClient { get; set; }
    public string? Description { get; set; }
    public string? Requirements { get; set; }
    public string? RequiredSkills { get; set; }
    public decimal? EstimatedValue { get; set; }
    public decimal? ProposedRate { get; set; }
    public string? ExpectedDuration { get; set; }
    public DateOnly? ExpectedStartDate { get; set; }
    public int? Probability { get; set; }
    public DigitalOpportunityStatus Status { get; set; } = DigitalOpportunityStatus.New;
    public int? OwnerId { get; set; }
    [JsonIgnore]
    public User? Owner { get; set; }
    public string? Notes { get; set; }
}

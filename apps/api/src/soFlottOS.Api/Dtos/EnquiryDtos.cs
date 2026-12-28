using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace soFlottOS.Api.Dtos;

/// <summary>A public website enquiry, protected by a single-use Turnstile token.</summary>
public sealed record CreateEnquiryRequest
{
    [Required] public string Division { get; init; } = string.Empty;
    [Required] public string Kind { get; init; } = string.Empty;
    public string Topic { get; init; } = "general";
    public string ExpressType { get; init; } = "direct";
    [Required] public Dictionary<string, string> Values { get; init; } = [];
    public bool Consent { get; init; }
    [JsonConverter(typeof(TurnstileTokenConverter))]
    public string? TurnstileToken { get; init; }
    public Guid SubmissionId { get; init; }
}

/// <summary>Confirms that Resend accepted the enquiry for delivery to the company inbox.</summary>
public sealed record EnquiryResponse(string Recipient);

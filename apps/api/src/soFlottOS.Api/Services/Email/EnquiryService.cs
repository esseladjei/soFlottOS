using System.Net;
using System.Net.Mail;
using soFlottOS.Api.Common;
using soFlottOS.Api.Dtos;

namespace soFlottOS.Api.Services.Email;

public interface IEnquiryService
{
    Task<EnquiryResponse> SendAsync(CreateEnquiryRequest request, CancellationToken ct);
}

public sealed class EnquiryService(
    ITurnstileVerifier verifier, IEmailSender sender, EmailOptions options) : IEnquiryService
{
    private const string Recipient = "info@soflott.de";
    private static readonly IReadOnlyDictionary<string, string> FieldLabels = new Dictionary<string, string>
    {
        ["company"] = "Company", ["name"] = "Name", ["email"] = "Email", ["phone"] = "Phone",
        ["country"] = "Country", ["message"] = "Message", ["pickup"] = "Pickup",
        ["delivery"] = "Delivery", ["date"] = "Delivery date", ["shipment"] = "Shipment",
        ["stops"] = "Stops", ["schedule"] = "Schedule", ["startDate"] = "Start date",
        ["engagement"] = "Engagement", ["area"] = "Area", ["volume"] = "Volume",
        ["timeline"] = "Timeline", ["budget"] = "Budget"
    };

    public async Task<EnquiryResponse> SendAsync(CreateEnquiryRequest request, CancellationToken ct)
    {
        Validate(request);
        await verifier.VerifyAsync(request.TurnstileToken, "contact", ct);
        if (!options.Enabled)
            throw new ExternalServiceException("Email delivery is unavailable. Please try again later.");

        var brand = request.Division == "express" ? "soFlott Express" : "soFlott Digital";
        var subject = request.Division == "express"
            ? "New business enquiry \u2013 soFlott Express"
            : "New contract enquiry \u2013 soFlott Digital";
        var lines = new List<string> { subject, $"Form: {request.Kind}" };
        if (request.Kind == "express-quote") lines.Add($"Delivery type: {request.ExpressType}");
        if (request.Kind == "contact") lines.Add($"Topic: {request.Topic}");
        foreach (var (key, label) in FieldLabels)
            if (request.Values.TryGetValue(key, out var value) && !string.IsNullOrWhiteSpace(value))
                lines.Add($"{label}: {value.Trim()}");
        lines.Add("Privacy consent: confirmed");
        var text = string.Join("\n\n", lines);
        var content = new EmailContent(subject,
            $"<h1>{WebUtility.HtmlEncode(brand)}</h1><pre style=\"white-space:pre-wrap\">{WebUtility.HtmlEncode(text)}</pre>",
            text, [])
        {
            From = request.Division == "express" ? "dispatch@soflott.de" : "digital@soflott.com",
            ReplyTo = request.Values["email"].Trim()
        };

        try
        {
            await sender.SendAsync(content, Recipient, $"enquiry-{request.Division}-{request.SubmissionId:N}", ct);
        }
        catch (EmailDeliveryException)
        {
            throw new ExternalServiceException("Your enquiry could not be sent. Please try again later.");
        }
        return new EnquiryResponse(Recipient);
    }

    private static void Validate(CreateEnquiryRequest request)
    {
        if (request.Division is not ("express" or "digital") ||
            request.Kind is not ("contact" or "express-quote" or "digital-proposal") ||
            request.Kind == "express-quote" && request.Division != "express" ||
            request.Kind == "digital-proposal" && request.Division != "digital" ||
            request.Topic is not ("express" or "digital" or "general") ||
            request.ExpressType is not ("direct" or "routes" or "subcontracting") ||
            request.SubmissionId == Guid.Empty || !request.Consent)
            throw new ValidationException("Invalid enquiry or missing privacy consent.");

        if (request.Values is null || request.Values.Count > FieldLabels.Count ||
            request.Values.Any(pair => !FieldLabels.ContainsKey(pair.Key) || pair.Value is null || pair.Value.Length > 5000) ||
            request.Values.Sum(pair => pair.Value.Length) > 20000)
            throw new ValidationException("Enquiry fields are invalid or too long.");

        var required = new List<string> { "name", "email" };
        if (request.Kind != "contact") required.Add("company");
        if (request.Kind is "contact" or "digital-proposal") required.Add("message");
        if (request.Kind == "express-quote")
            required.AddRange(request.ExpressType switch
            {
                "direct" => ["pickup", "delivery", "shipment"],
                "routes" => ["stops", "schedule", "shipment"],
                _ => new[] { "area", "volume" }
            });
        if (required.Any(key => !request.Values.TryGetValue(key, out var value) || string.IsNullOrWhiteSpace(value)))
            throw new ValidationException("Please complete all required enquiry fields.");

        var email = request.Values["email"].Trim();
        if (email.Length > 254 || !EmailOptions.IsMailbox(email) ||
            !MailAddress.TryCreate(email, out var address) || address.Address != email)
            throw new ValidationException("Please enter a valid email address.");
    }
}

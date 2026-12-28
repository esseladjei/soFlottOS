using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection;
using soFlottOS.Api.Common;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Endpoints;
using soFlottOS.Api.Services.Email;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class EnquiryTests
{
    [Theory]
    [InlineData("express", "express-quote", "dispatch@soflott.de", "New business enquiry \u2013 soFlott Express")]
    [InlineData("digital", "digital-proposal", "digital@soflott.com", "New contract enquiry \u2013 soFlott Digital")]
    [InlineData("express", "contact", "dispatch@soflott.de", "New business enquiry \u2013 soFlott Express")]
    [InlineData("digital", "contact", "digital@soflott.com", "New contract enquiry \u2013 soFlott Digital")]
    public async Task SendsCorrectDivisionHeadersAndEncodedDetails(string division, string kind, string from, string subject)
    {
        var verifier = new Verifier();
        var sender = new Sender();
        var request = Request(division, kind);
        var response = await Service(verifier, sender).SendAsync(request, CancellationToken.None);
        Assert.Equal("info@soflott.de", response.Recipient);
        Assert.Equal("info@soflott.de", sender.Recipient);
        Assert.Equal(from, sender.Content!.From);
        Assert.Equal(subject, sender.Content.Subject);
        Assert.Equal("alex@example.com", sender.Content.ReplyTo);
        Assert.Equal($"enquiry-{division}-{request.SubmissionId:N}", sender.Key);
        Assert.Contains("Message: <script>alert('test')</script>", sender.Content.Text);
        Assert.Contains("&lt;script&gt;", sender.Content.Html);
        Assert.DoesNotContain("<script>", sender.Content.Html);
        Assert.Equal("contact", verifier.Action);
        Assert.Equal("fresh-token", verifier.Token);
    }

    [Theory]
    [InlineData("direct", "pickup")]
    [InlineData("routes", "stops")]
    [InlineData("routes", "schedule")]
    [InlineData("subcontracting", "area")]
    [InlineData("subcontracting", "volume")]
    public async Task RejectsMissingRequiredExpressDetailsBeforeExternalCalls(string type, string missing)
    {
        var request = Request("express", "express-quote") with { ExpressType = type };
        request.Values.Remove(missing);
        var verifier = new Verifier();
        var sender = new Sender();
        await Assert.ThrowsAsync<ValidationException>(() => Service(verifier, sender).SendAsync(request, CancellationToken.None));
        Assert.Null(verifier.Token);
        Assert.Null(sender.Content);
    }

    [Theory]
    [InlineData("consent")]
    [InlineData("id")]
    [InlineData("email")]
    [InlineData("unknown-field")]
    [InlineData("too-long")]
    [InlineData("null-values")]
    [InlineData("wrong-kind")]
    public async Task RejectsInvalidRequestsWithoutSending(string invalid)
    {
        var request = Request("express", "contact");
        request = invalid switch
        {
            "consent" => request with { Consent = false },
            "id" => request with { SubmissionId = Guid.Empty },
            "null-values" => request with { Values = null! },
            "wrong-kind" => request with { Kind = "digital-proposal" },
            _ => request
        };
        if (invalid == "email") request.Values["email"] = "alex@example.com\r\nBcc: victim@example.com";
        if (invalid == "unknown-field") request.Values["to"] = "victim@example.com";
        if (invalid == "too-long") request.Values["message"] = new string('x', 5001);
        var verifier = new Verifier();
        var sender = new Sender();
        await Assert.ThrowsAsync<ValidationException>(() => Service(verifier, sender).SendAsync(request, CancellationToken.None));
        Assert.Null(verifier.Token);
        Assert.Null(sender.Content);
    }

    [Fact]
    public async Task VerificationFailureAndDisabledEmailNeverSend()
    {
        var sender = new Sender();
        await Assert.ThrowsAsync<ForbiddenException>(() =>
            Service(new Verifier { Reject = true }, sender).SendAsync(Request("digital", "contact"), CancellationToken.None));
        Assert.Null(sender.Content);
        var verifier = new Verifier();
        await Assert.ThrowsAsync<ExternalServiceException>(() =>
            new EnquiryService(verifier, sender, new EmailOptions()).SendAsync(Request("express", "contact"), CancellationToken.None));
        Assert.Equal("fresh-token", verifier.Token);
        Assert.Null(sender.Content);
    }

    [Fact]
    public async Task EndpointReportsSuccessOnlyAfterSenderAcceptanceAndReturnsProblemsOnFailure()
    {
        var sender = new Sender();
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.Services.AddSingleton<IEnquiryService>(Service(new Verifier(), sender));
        builder.Services.AddExceptionHandler<ApiExceptionHandler>();
        builder.Services.AddProblemDetails();
        builder.Services.AddRateLimiter(options =>
            options.AddFixedWindowLimiter("enquiries", limiter => { limiter.PermitLimit = 100; limiter.Window = TimeSpan.FromMinutes(1); }));
        await using var app = builder.Build();
        app.UseExceptionHandler();
        app.UseRateLimiter();
        app.MapEnquiryEndpoints();
        await app.StartAsync();
        try
        {
            using var client = new HttpClient { BaseAddress = new Uri(Assert.Single(app.Urls)) };
            using var accepted = await client.PostAsJsonAsync("/api/enquiries", Request("digital", "digital-proposal"));
            Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
            Assert.True(accepted.Headers.CacheControl!.NoStore);
            Assert.Equal("info@soflott.de", (await accepted.Content.ReadFromJsonAsync<EnquiryResponse>())!.Recipient);

            sender.Fail = true;
            using var failed = await client.PostAsJsonAsync("/api/enquiries", Request("express", "contact"));
            Assert.Equal(HttpStatusCode.BadGateway, failed.StatusCode);
            Assert.Contains("could not be sent", await failed.Content.ReadAsStringAsync());
            Assert.DoesNotContain("provider secret", await failed.Content.ReadAsStringAsync());

            sender.Content = null;
            using var invalid = await client.PostAsJsonAsync("/api/enquiries", Request("express", "contact") with { Consent = false });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            Assert.Null(sender.Content);

            foreach (var token in new[] { "", new string('x', 2049) })
            {
                using var unverified = await client.PostAsJsonAsync("/api/enquiries",
                    Request("express", "contact") with { TurnstileToken = token });
                Assert.Equal(HttpStatusCode.Forbidden, unverified.StatusCode);
                Assert.Null(sender.Content);
            }

            var oversizedRequest = Request("express", "contact");
            oversizedRequest.Values["message"] = new string('x', 70000);
            using var oversized = await client.PostAsJsonAsync("/api/enquiries", oversizedRequest);
            Assert.Equal(HttpStatusCode.RequestEntityTooLarge, oversized.StatusCode);
        }
        finally
        {
            await app.StopAsync();
        }
    }

    private static EnquiryService Service(Verifier verifier, Sender sender) =>
        new(verifier, sender, new EmailOptions { Enabled = true });

    private static CreateEnquiryRequest Request(string division, string kind) => new()
    {
        Division = division, Kind = kind, Consent = true, TurnstileToken = "fresh-token", SubmissionId = Guid.NewGuid(),
        Values = new()
        {
            ["name"] = "Alex", ["email"] = "alex@example.com", ["company"] = "Example",
            ["message"] = "<script>alert('test')</script>", ["pickup"] = "Augsburg", ["delivery"] = "Munich",
            ["shipment"] = "Two parcels", ["stops"] = "Augsburg, Munich", ["schedule"] = "Daily",
            ["area"] = "Bavaria", ["volume"] = "10 parcels"
        }
    };

    private sealed class Verifier : ITurnstileVerifier
    {
        public bool Reject { get; init; }
        public string? Token { get; private set; }
        public string? Action { get; private set; }
        public Task VerifyAsync(string? token, string expectedAction, CancellationToken ct)
        {
            Token = token;
            Action = expectedAction;
            if (Reject || string.IsNullOrWhiteSpace(token) || token.Length > 2048)
                throw new ForbiddenException("Security verification failed. Please complete a new challenge.");
            return Task.CompletedTask;
        }
    }

    private sealed class Sender : IEmailSender
    {
        public bool Fail { get; set; }
        public EmailContent? Content { get; set; }
        public string? Recipient { get; private set; }
        public string? Key { get; private set; }
        public Task<string> SendAsync(EmailContent content, string recipient, string idempotencyKey, CancellationToken cancellationToken = default)
        {
            Content = content;
            Recipient = recipient;
            Key = idempotencyKey;
            if (Fail) throw new EmailDeliveryException("provider secret", true);
            return Task.FromResult("resend-id");
        }
    }
}

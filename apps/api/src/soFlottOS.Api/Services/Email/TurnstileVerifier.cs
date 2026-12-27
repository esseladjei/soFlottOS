using System.Net.Http.Json;
using System.Diagnostics;
using System.Diagnostics.Metrics;
using System.Text.Json;
using System.Text.Json.Serialization;
using soFlottOS.Api.Common;

namespace soFlottOS.Api.Services.Email;

public interface ITurnstileVerifier
{
    Task VerifyAsync(string? token, string expectedAction, CancellationToken ct);
}

public sealed class TurnstileVerifier(
    HttpClient client, TurnstileOptions options,
    IHttpContextAccessor contextAccessor, ILogger<TurnstileVerifier> logger) : ITurnstileVerifier
{
    private static readonly Meter Meter = new("soFlottOS.Turnstile");
    private static readonly Histogram<double> Latency = Meter.CreateHistogram<double>("turnstile.siteverify.duration", "ms");
    private static readonly Counter<long> Rejections = Meter.CreateCounter<long>("turnstile.rejections");

    public async Task VerifyAsync(string? token, string expectedAction, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 2048)
            throw Reject("missing_or_malformed_token", expectedAction);
        if (options.ExpectedHostnames.Length == 0)
            throw Reject("no_expected_hostnames_configured", expectedAction);
        if (!options.ExpectedActions.Contains(expectedAction, StringComparer.Ordinal))
            throw Reject("unknown_expected_action", expectedAction);
        if (string.IsNullOrWhiteSpace(options.Secret))
            throw Reject("missing_secret", expectedAction);

        var started = Stopwatch.GetTimestamp();
        var outcome = "rejected";
        try
        {
            using var form = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["secret"] = options.Secret,
                ["response"] = token,
                ["remoteip"] = contextAccessor.HttpContext?.Connection.RemoteIpAddress?.ToString() ?? string.Empty
            });
            using var response = await client.PostAsync("siteverify", form, ct);
            if (response.StatusCode != System.Net.HttpStatusCode.OK)
                throw Reject($"siteverify_http_{(int)response.StatusCode}", expectedAction);

            var result = await response.Content.ReadFromJsonAsync<VerificationResult>(ct);
            if (result is null)
                throw Reject("invalid_siteverify_response", expectedAction);
            if (!result.Success)
                throw Reject("siteverify_rejected", expectedAction, result);
            if (result.Action != expectedAction)
                throw Reject("action_mismatch", expectedAction, result);
            if (!options.ExpectedHostnames.Contains(result.Hostname, StringComparer.OrdinalIgnoreCase))
                throw Reject("hostname_not_allowed", expectedAction, result);
            outcome = "success";
        }
        catch (HttpRequestException)
        {
            throw Reject("siteverify_unreachable", expectedAction);
        }
        catch (JsonException)
        {
            throw Reject("invalid_siteverify_response", expectedAction);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw Reject("siteverify_timeout", expectedAction);
        }
        finally
        {
            if (ct.IsCancellationRequested) outcome = "cancelled";
            Latency.Record(Stopwatch.GetElapsedTime(started).TotalMilliseconds,
                new KeyValuePair<string, object?>("action", expectedAction),
                new KeyValuePair<string, object?>("outcome", outcome));
        }
    }

    private ForbiddenException Reject(string reason, string expectedAction, VerificationResult? result = null)
    {
        logger.LogWarning(
            "Turnstile rejected: {Reason}; codes={ErrorCodes}; hostname={Hostname}; action={Action}; expectedAction={ExpectedAction}; requestId={RequestId}",
            reason, string.Join(",", result?.ErrorCodes ?? []), result?.Hostname, result?.Action,
            expectedAction, contextAccessor.HttpContext?.TraceIdentifier ?? Activity.Current?.TraceId.ToString());
        Rejections.Add(1, new KeyValuePair<string, object?>("reason", reason),
            new KeyValuePair<string, object?>("action", expectedAction));
        return new ForbiddenException("Security verification failed. Please complete a new challenge.");
    }

    private sealed record VerificationResult(
        bool Success, string? Hostname, string? Action,
        [property: JsonPropertyName("error-codes")] string[]? ErrorCodes);
}

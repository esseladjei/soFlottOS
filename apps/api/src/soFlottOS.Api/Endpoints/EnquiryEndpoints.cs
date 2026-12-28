using Microsoft.AspNetCore.Http.HttpResults;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services.Email;

namespace soFlottOS.Api.Endpoints;

public static class EnquiryEndpoints
{
    public static IEndpointRouteBuilder MapEnquiryEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/enquiries", async Task<Ok<EnquiryResponse>> (
                CreateEnquiryRequest request, IEnquiryService service, CancellationToken ct) =>
            TypedResults.Ok(await service.SendAsync(request, ct)))
            .AllowAnonymous()
            .RequireRateLimiting("enquiries")
            .AddEndpointFilter(EndpointFilters.NoStore)
            .WithTags("Enquiries")
            .WithName("SendWebsiteEnquiry")
            .WithSummary("Send a verified Express or Digital website enquiry")
            .WithDescription("Validates required fields, consent and Turnstile before sending through Resend. Success means provider acceptance, not confirmed inbox delivery.")
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status429TooManyRequests)
            .ProducesProblem(StatusCodes.Status502BadGateway)
            .WithMetadata(new Microsoft.AspNetCore.Mvc.RequestSizeLimitAttribute(65536));
        return endpoints;
    }
}

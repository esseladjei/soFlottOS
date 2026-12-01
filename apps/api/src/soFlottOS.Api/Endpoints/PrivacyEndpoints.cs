using soFlottOS.Api.Common;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services;

namespace soFlottOS.Api.Endpoints;

/// <summary>Maps consent and GDPR data-request routes.</summary>
public static class PrivacyEndpoints
{
    public static IEndpointRouteBuilder MapPrivacyEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var privacyRoutes = endpoints.MapGroup("/api/privacy")
            .WithTags("Privacy")
            .AddEndpointFilter(EndpointFilters.NoStore);

        privacyRoutes.MapPost("/consent", async (
                RecordConsentRequest request,
                IConsentService service,
                CancellationToken ct) =>
            {
                await service.RecordAsync(request, ct);
                return Results.NoContent();
            }).AllowAnonymous()
            .RequireRateLimiting("privacy")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        privacyRoutes.MapGet("/consent/history", async (
                    Guid consentId,
                    CancellationToken ct,
                    IConsentService service,
                    int take = ConsentService.DefaultHistoryLength) =>
                Results.Ok(await service.GetHistoryAsync(consentId, take, ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin))
            .ProducesProblem(StatusCodes.Status404NotFound);

        privacyRoutes.MapPost("/data-request", async (
                CreatePrivacyRequestRequest request,
                IPrivacyRequestService service,
                CancellationToken ct) =>
            {
                var response = await service.CreateAsync(request, ct);
                return Results.Created($"/api/privacy/data-request/{response.Id}", response);
            }).AllowAnonymous()
            .RequireRateLimiting("privacy")
            .ProducesProblem(StatusCodes.Status400BadRequest);

        privacyRoutes.MapGet("/data-request/{id:guid}", async (
                    Guid id,
                    IPrivacyRequestService service,
                    CancellationToken ct) =>
                Results.Ok(await service.GetStatusAsync(id, ct)))
            .AllowAnonymous()
            .RequireRateLimiting("privacy")
            .ProducesProblem(StatusCodes.Status404NotFound);

        privacyRoutes.MapGet("/data-requests", async (
                    CancellationToken ct,
                    IPrivacyRequestService service,
                    PrivacyRequestStatus? status) =>
                Results.Ok(await service.ListAsync(status, ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        privacyRoutes.MapPut("/data-requests/{id:guid}/status", async (
                    Guid id,
                    UpdatePrivacyRequestStatusRequest request,
                    IPrivacyRequestService service,
                    CancellationToken ct) =>
                Results.Ok(await service.UpdateStatusAsync(id, request, ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin))
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }
}
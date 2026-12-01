using soFlottOS.Api.Common;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services;

namespace soFlottOS.Api.Endpoints;

/// <summary>Maps driver profile and delivery routes.</summary>
public static class DriverEndpoints
{
    public static IEndpointRouteBuilder MapDriverEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var driverRoutes = endpoints.MapGroup("/api/driver")
            .WithTags("Driver")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Driver));

        driverRoutes.MapGet("/me", async (
                HttpContext httpContext,
                IDriverService service,
                CancellationToken ct) =>
            Results.Ok(await service.GetProfileAsync(httpContext.User.GetCurrentUser().UserId, ct)));

        driverRoutes.MapPut("/availability", async (
                    UpdateAvailabilityRequest request,
                    HttpContext httpContext,
                    IDriverService service,
                    CancellationToken ct) =>
                Results.Ok(await service.UpdateAvailabilityAsync(
                    httpContext.User.GetCurrentUser().UserId, request, ct)))
            .ProducesProblem(StatusCodes.Status409Conflict);

        driverRoutes.MapGet("/jobs", async (
                HttpContext httpContext,
                IDriverService service,
                CancellationToken ct) =>
            Results.Ok(await service.GetJobsAsync(httpContext.User.GetCurrentUser().UserId, ct)));

        driverRoutes.MapPut("/jobs/{id:int}/start", async (
                int id,
                HttpContext httpContext,
                IDriverService service,
                CancellationToken ct) =>
            Results.Ok(await service.StartTransitAsync(
                httpContext.User.GetCurrentUser().UserId, id, ct)));

        driverRoutes.MapPost("/jobs/{id:int}/pod", async (
                    int id,
                    ProofOfDeliveryRequest request,
                    HttpContext httpContext,
                    IDriverService service,
                    CancellationToken ct) =>
                Results.Ok(await service.CaptureProofOfDeliveryAsync(
                    httpContext.User.GetCurrentUser().UserId, id, request, ct)))
            .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoints;
    }
}
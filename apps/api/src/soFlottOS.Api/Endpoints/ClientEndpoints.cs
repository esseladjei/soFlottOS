using soFlottOS.Api.Common;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services;

namespace soFlottOS.Api.Endpoints;

/// <summary>Maps client CRM and self-service routes.</summary>
public static class ClientEndpoints
{
    public static IEndpointRouteBuilder MapClientEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var clientRoutes = endpoints.MapGroup("/api/clients").WithTags("Clients").RequireAuthorization();

        clientRoutes.MapGet("/", async (IClientService service, CancellationToken ct) =>
                Results.Ok(await service.ListAsync(ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        clientRoutes.MapPost("/", async (
            SaveClientRequest request,
            IClientService service,
            CancellationToken ct) =>
        {
            var client = await service.CreateAsync(request, ct);
            return Results.Created($"/api/clients/{client.Id}", client);
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        clientRoutes.MapGet("/me", async (
                    HttpContext httpContext,
                    IClientService service,
                    CancellationToken ct) =>
                Results.Ok(await service.GetMineAsync(httpContext.User.GetCurrentUser(), ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Client));

        clientRoutes.MapGet("/{id:int}", async (
                    int id,
                    HttpContext httpContext,
                    IClientService service,
                    CancellationToken ct) =>
                Results.Ok(await service.GetAsync(id, httpContext.User.GetCurrentUser(), ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin, Roles.Client))
            .ProducesProblem(StatusCodes.Status404NotFound);

        clientRoutes.MapPut("/{id:int}", async (
                    int id,
                    SaveClientRequest request,
                    HttpContext httpContext,
                    IClientService service,
                    CancellationToken ct) =>
                Results.Ok(await service.UpdateAsync(
                    id, request, httpContext.User.GetCurrentUser(), ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin, Roles.Client));

        return endpoints;
    }
}
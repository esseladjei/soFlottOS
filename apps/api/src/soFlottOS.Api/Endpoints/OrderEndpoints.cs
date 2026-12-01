using soFlottOS.Api.Common;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services;

namespace soFlottOS.Api.Endpoints;

/// <summary>Maps order quoting, booking and dispatch routes.</summary>
public static class OrderEndpoints
{
    public static IEndpointRouteBuilder MapOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var orderRoutes = endpoints.MapGroup("/api/orders").WithTags("Orders").RequireAuthorization();

        orderRoutes.MapPost("/quote", async (
                    QuoteOrderRequest request,
                    HttpContext httpContext,
                    IOrderService service,
                    CancellationToken ct) =>
                Results.Ok(await service.QuoteAsync(request, httpContext.User.GetCurrentUser(), ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin, Roles.Client));

        orderRoutes.MapPost("/", async (
            CreateOrderRequest request,
            HttpContext httpContext,
            IOrderService service,
            CancellationToken ct) =>
        {
            var order = await service.CreateAsync(request, httpContext.User.GetCurrentUser(), ct);
            return Results.Created($"/api/orders/{order.Id}", order);
        }).RequireAuthorization(policy => policy.RequireRole(Roles.Admin, Roles.Client));

        orderRoutes.MapGet("/", async (
                    CancellationToken ct,
                    IOrderService service,
                    OrderStatus? status) =>
                Results.Ok(await service.ListAsync(status, ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        orderRoutes.MapGet("/mine", async (
                    HttpContext httpContext,
                    IOrderService service,
                    CancellationToken ct) =>
                Results.Ok(await service.ListMineAsync(httpContext.User.GetCurrentUser(), ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Client));

        orderRoutes.MapGet("/{id:int}", async (
                    int id,
                    HttpContext httpContext,
                    IOrderService service,
                    CancellationToken ct) =>
                Results.Ok(await service.GetAsync(id, httpContext.User.GetCurrentUser(), ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin, Roles.Client, Roles.Driver))
            .ProducesProblem(StatusCodes.Status404NotFound);

        orderRoutes.MapPut("/{id:int}/assign", async (
                    int id,
                    AssignOrderRequest request,
                    IOrderService service,
                    CancellationToken ct) =>
                Results.Ok(await service.AssignAsync(id, request, ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin))
            .ProducesProblem(StatusCodes.Status409Conflict);

        orderRoutes.MapPut("/{id:int}/cancel", async (
                    int id,
                    HttpContext httpContext,
                    IOrderService service,
                    CancellationToken ct) =>
                Results.Ok(await service.CancelAsync(id, httpContext.User.GetCurrentUser(), ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin, Roles.Client))
            .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoints;
    }
}
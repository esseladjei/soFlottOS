using soFlottOS.Api.Common;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services;

namespace soFlottOS.Api.Endpoints;

/// <summary>Maps invoice read and payment-status routes.</summary>
public static class InvoiceEndpoints
{
    public static IEndpointRouteBuilder MapInvoiceEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var invoiceRoutes = endpoints.MapGroup("/api/invoices").WithTags("Invoices").RequireAuthorization();

        invoiceRoutes.MapGet("/", async (
                    CancellationToken ct,
                    IInvoiceService service,
                    InvoiceStatus? status) =>
                Results.Ok(await service.ListAsync(status, ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        invoiceRoutes.MapGet("/mine", async (
                    HttpContext httpContext,
                    IInvoiceService service,
                    CancellationToken ct) =>
                Results.Ok(await service.ListMineAsync(httpContext.User.GetCurrentUser(), ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Client));

        invoiceRoutes.MapGet("/{id:int}", async (
                    int id,
                    HttpContext httpContext,
                    IInvoiceService service,
                    CancellationToken ct) =>
                Results.Ok(await service.GetAsync(id, httpContext.User.GetCurrentUser(), ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin, Roles.Client))
            .ProducesProblem(StatusCodes.Status404NotFound);

        invoiceRoutes.MapPut("/{id:int}/status", async (
                    int id,
                    UpdateInvoiceStatusRequest request,
                    IInvoiceService service,
                    CancellationToken ct) =>
                Results.Ok(await service.UpdateStatusAsync(id, request, ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin))
            .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoints;
    }
}
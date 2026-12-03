using soFlottOS.Api.Common;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services;

namespace soFlottOS.Api.Endpoints;

public static class BillingEndpoints
{
    public static IEndpointRouteBuilder MapBillingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var group = endpoints.MapGroup("/api/billing").WithTags("Billing")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
        group.MapGet("/work", async (BillingWorkService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        group.MapPost("/work", async (CreateBillableWorkRequest request, BillingWorkService service, CancellationToken ct) =>
            Results.Ok(await service.CreateAsync(request, ct)));
        group.MapPost("/work/{id:int}/approve", async (int id, BillingWorkActionRequest request, HttpContext context, BillingWorkService service, CancellationToken ct) =>
            Results.Ok(await service.ApproveAsync(id, request.Evidence, context.User.GetCurrentUser(), ct)));
        group.MapPost("/work/{id:int}/hold", async (int id, BillingWorkActionRequest request, BillingWorkService service, CancellationToken ct) =>
            Results.Ok(await service.HoldAsync(id, request.Reason, ct)));
        group.MapPost("/work/{id:int}/settlement", async (int id, SelfBillingSettlementRequest request, BillingWorkService service, CancellationToken ct) =>
            Results.Ok(await service.SettleAsync(id, request, ct)));
        group.MapPost("/sync-deliveries", async (BillingWorkService service, CancellationToken ct) =>
            Results.Ok(new { created = await service.SyncDeliveriesAsync(ct) }));
        group.MapGet("/settings", async (BillingInvoiceService service, CancellationToken ct) => Results.Ok(await service.SettingsAsync(ct)));
        group.MapPut("/settings", async (UpdateBillingSettingsRequest request, BillingInvoiceService service, CancellationToken ct) =>
            Results.Ok(await service.SaveSettingsAsync(request, ct)));
        group.MapGet("/invoices", async (BillingInvoiceService service, CancellationToken ct) => Results.Ok(await service.ListAsync(ct)));
        group.MapGet("/invoices/{id:int}", async (int id, BillingInvoiceService service, CancellationToken ct) => Results.Ok(await service.GetAsync(id, ct)));
        group.MapPost("/invoices", async (CreateBillingInvoiceRequest request, BillingInvoiceService service, CancellationToken ct) =>
            Results.Ok(await service.DraftAsync(request, ct)));
        group.MapPost("/invoices/{id:int}/void-draft", async (int id, BillingInvoiceService service, CancellationToken ct) =>
            Results.Ok(await service.VoidDraftAsync(id, ct)));
        return endpoints;
    }
}

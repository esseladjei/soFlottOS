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
            Results.Ok(await service.ApproveAsync(id, request.Evidence, context.User.GetCurrentUser(), ct, request.TaxEvidence)));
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
        group.MapPost("/invoices", async (CreateBillingInvoiceRequest request, BillingInvoiceService service, CancellationToken ct) =>
            Results.Ok(await service.DraftAsync(request, ct)));
        group.MapPost("/prepare-drafts", async (PrepareBillingDraftsRequest request, BillingInvoiceService service, CancellationToken ct) =>
            Results.Ok(await service.PrepareDraftsAsync(request, ct)));
        group.MapPut("/invoices/{id:int}/buyer-reference", async (int id, UpdateBuyerReferenceRequest request, BillingInvoiceService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateBuyerReferenceAsync(id, request, ct)));
        group.MapPost("/invoices/{id:int}/void-draft", async (int id, BillingInvoiceService service, CancellationToken ct) =>
            Results.Ok(await service.VoidDraftAsync(id, ct)));
        group.MapPost("/invoices/{id:int}/issue", async (int id, BillingInvoiceService service, CancellationToken ct) =>
            Results.Ok(await service.IssueAsync(id, ct)));
        group.MapPost("/invoices/{id:int}/payments", async (int id, BillingPaymentRequest request, BillingInvoiceService service, CancellationToken ct) =>
            Results.Ok(await service.PaymentAsync(id, request, ct)));
        group.MapPost("/invoices/{id:int}/credit", async (int id, BillingCreditRequest request, BillingInvoiceService service, CancellationToken ct) =>
            Results.Ok(await service.CreditAsync(id, request, ct)));
        endpoints.MapGet("/api/billing/invoices/mine", async (HttpContext context, BillingInvoiceService service, CancellationToken ct) =>
                Results.Ok(await service.ListMineAsync(context.User.GetCurrentUser(), ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Client)).WithTags("Billing");
        endpoints.MapGet("/api/billing/invoices/order/{orderId:int}", async (int orderId, HttpContext context,
                BillingInvoiceService service, CancellationToken ct) =>
                Results.Ok(await service.GetForOrderAsync(orderId, context.User.GetCurrentUser(), ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Client)).WithTags("Billing");
        endpoints.MapGet("/api/billing/invoices/{id:int}", async (int id, HttpContext context, BillingInvoiceService service, CancellationToken ct) =>
                Results.Ok(await service.GetAuthorizedAsync(id, context.User.GetCurrentUser(), ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin, Roles.Client)).WithTags("Billing");
        return endpoints;
    }
}

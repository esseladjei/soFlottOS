using soFlottOS.Api.Common;

namespace soFlottOS.Api.Services.BillingDocuments;

public static class BillingDocumentRegistration
{
    public static IServiceCollection AddBillingDocuments(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetSection("BillingDocuments").Get<BillingDocumentOptions>() ?? new();
        if (options.TimeoutSeconds is < 1 or > 600 || string.IsNullOrWhiteSpace(options.JavaPath) ||
            string.IsNullOrWhiteSpace(options.MustangJarPath))
            throw new InvalidOperationException(
                "BillingDocuments requires valid JavaPath, MustangJarPath and TimeoutSeconds (1-600).");
        services.AddSingleton(options);
        services.AddSingleton<IInvoiceDocumentEngine, MustangDocumentEngine>();
        services.AddScoped<IBillingDocumentIssuer, BillingDocumentIssuer>();
        services.AddScoped<BillingDocumentDeliveryService>();
        return services;
    }

    public static IEndpointRouteBuilder MapBillingDocumentEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var documents = endpoints.MapGroup("/api/billing/invoices").WithTags("Billing")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin, Roles.Client));
        documents.MapGet("/{id:int}/documents/{format}", async (int id, string format, HttpContext context,
            BillingDocumentDeliveryService service, CancellationToken ct) =>
        {
            var artifact = await service.DownloadAsync(id, format, context.User.GetCurrentUser(), ct);
            context.Response.Headers.CacheControl = "private, no-store";
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            return Results.File(artifact.Content, format == "pdf" ? "application/pdf" : "application/xml",
                $"invoice-{id}.{format}");
        });
        var delivery = endpoints.MapGroup("/api/billing/invoices").WithTags("Billing")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
        delivery.MapPost("/{id:int}/send", async (int id, BillingSendRequest request, HttpContext context,
                BillingDocumentDeliveryService service, CancellationToken ct) =>
            Results.Ok(await service.SendAsync(id, request, context.User.GetCurrentUser(), ct)));
        delivery.MapGet("/{id:int}/dispatches", async (int id, HttpContext context,
                BillingDocumentDeliveryService service, CancellationToken ct) =>
            Results.Ok(await service.DispatchesAsync(id, context.User.GetCurrentUser(), ct)));
        return endpoints;
    }
}
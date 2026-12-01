namespace soFlottOS.Api.Endpoints;

/// <summary>Shared endpoint filters for response behavior.</summary>
internal static class EndpointFilters
{
    public static async ValueTask<object?> NoStore(
        EndpointFilterInvocationContext context,
        EndpointFilterDelegate next)
    {
        var headers = context.HttpContext.Response.Headers;
        headers.CacheControl = "no-store, no-cache";
        headers.Pragma = "no-cache";
        headers.Expires = "-1";
        return await next(context);
    }
}
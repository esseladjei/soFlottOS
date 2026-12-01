using soFlottOS.Api.Common;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services;

namespace soFlottOS.Api.Endpoints;

/// <summary>Maps booking-availability read and management routes.</summary>
public static class BookingAvailabilityEndpoints
{
    public static IEndpointRouteBuilder MapBookingAvailabilityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var bookingAvailabilityRoutes = endpoints.MapGroup("/api/booking-availability")
            .WithTags("Booking availability")
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin, Roles.Client));

        bookingAvailabilityRoutes.MapGet("/", async (BookingAvailabilityService service, CancellationToken ct) =>
            Results.Ok(await service.GetAsync(ct)));

        bookingAvailabilityRoutes.MapPut("/", async (
                    SaveBookingAvailabilityRequest request,
                    BookingAvailabilityService service,
                    CancellationToken ct) =>
                Results.Ok(await service.SaveAsync(request, ct)))
            .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

        return endpoints;
    }
}
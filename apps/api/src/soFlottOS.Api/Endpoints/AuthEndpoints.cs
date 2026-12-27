using System.Diagnostics;
using Microsoft.AspNetCore.Http.HttpResults;
using soFlottOS.Api.Common;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Services;
using soFlottOS.Api.Services.Security;
using soFlottOS.Api.Services.Email;

namespace soFlottOS.Api.Endpoints;

/// <summary>Maps authentication and account-recovery routes.</summary>
public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var authRoutes = endpoints.MapGroup("/api/auth")
            .WithTags("Auth")
            .RequireRateLimiting("auth")
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .AddEndpointFilter(EndpointFilters.NoStore);

        authRoutes.MapPost("forgot-password", async (
            ForgotPasswordRequest request, ITurnstileVerifier verifier,
            PasswordResetService passwordReset, CancellationToken cancellationToken) =>
        {
            await verifier.VerifyAsync(request.TurnstileToken, "password_reset", cancellationToken);
            return await ForgotPasswordAsync(request, passwordReset, cancellationToken);
        }).AllowAnonymous();

        authRoutes.MapPost("reset-password", async (
            ResetPasswordRequest request,
            ITurnstileVerifier verifier,
            PasswordResetService passwordReset,
            CancellationToken cancellationToken) =>
        {
            await verifier.VerifyAsync(request.TurnstileToken, "password_reset", cancellationToken);
            await passwordReset.ResetAsync(request, cancellationToken);
            return Results.NoContent();
        }).AllowAnonymous().ProducesProblem(StatusCodes.Status400BadRequest);

        authRoutes.MapPost("login", async (
                    LoginRequest request,
                    ITurnstileVerifier verifier,
                    IAuthService authService,
                    CancellationToken cancellationToken) =>
        {
            await verifier.VerifyAsync(request.TurnstileToken, "login", cancellationToken);
            return Results.Ok(await authService.LoginAsync(request, cancellationToken));
        })
            .AllowAnonymous()
            .ProducesProblem(StatusCodes.Status401Unauthorized);

        authRoutes.MapPost("register/client", async (
            RegisterClientRequest request,
            ITurnstileVerifier verifier,
            IAuthService authService,
            CancellationToken cancellationToken) =>
        {
            await verifier.VerifyAsync(request.TurnstileToken, "signup", cancellationToken);
            var response = await authService.RegisterClientAsync(request, cancellationToken);
            return Results.Created($"/api/clients/{response.ClientId}", response);
        }).AllowAnonymous().ProducesProblem(StatusCodes.Status409Conflict);

        authRoutes.MapGet("me", async (
                    HttpContext httpContext,
                    IAuthService authService,
                    CancellationToken cancellationToken) =>
                Results.Ok(await authService.GetCurrentUserAsync(
                    httpContext.User.GetCurrentUser(), cancellationToken)))
            .RequireAuthorization();

        return endpoints;
    }

    public static async Task<NoContent> ForgotPasswordAsync(
        ForgotPasswordRequest request,
        PasswordResetService passwordReset,
        CancellationToken cancellationToken)
    {
        var started = Stopwatch.GetTimestamp();
        try
        {
            await passwordReset.ForgotAsync(request, cancellationToken);
        }
        finally
        {
            var remaining = TimeSpan.FromMilliseconds(500) - Stopwatch.GetElapsedTime(started);
            if (remaining > TimeSpan.Zero)
                await Task.Delay(remaining, cancellationToken);
        }

        return TypedResults.NoContent();
    }
}
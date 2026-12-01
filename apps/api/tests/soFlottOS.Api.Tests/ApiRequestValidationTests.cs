using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using soFlottOS.Api.Common;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Dtos;
using soFlottOS.Api.Dtos.Pricing;
using soFlottOS.Api.Services.Pricing;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class ApiRequestValidationTests
{
    [Fact]
    public async Task BadHttpRequest_Returns400ProblemDetails()
    {
        var context = new DefaultHttpContext();
        context.Request.Path = "/api/orders";
        context.Response.Body = new MemoryStream();
        var handler = new ApiExceptionHandler(NullLogger<ApiExceptionHandler>.Instance);

        var handled = await handler.TryHandleAsync(
            context,
            new BadHttpRequestException("Invalid query parameter.", StatusCodes.Status400BadRequest),
            CancellationToken.None);

        Assert.True(handled);
        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);

        context.Response.Body.Position = 0;
        using var problem = await JsonDocument.ParseAsync(context.Response.Body);
        Assert.Equal(StatusCodes.Status400BadRequest, problem.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Bad Request", problem.RootElement.GetProperty("title").GetString());
        Assert.Equal("/api/orders", problem.RootElement.GetProperty("instance").GetString());
        Assert.True(problem.RootElement.TryGetProperty("traceId", out _));
    }

    [Fact]
    public void NullRequiredRequestMembers_AreRejectedByDataAnnotations()
    {
        AssertInvalid(new RegisterClientRequest { Country = null! });
        AssertInvalid(new SaveClientRequest { Country = null! });
        AssertInvalid(new SaveCostProfileRequest(
            "Profile", null, BusinessUnit.Express, null, null,
            RiskAllowanceMethod.None, 0m, null!));
        AssertInvalid(new SavePricingProfileRequest(
            "Profile", null, BusinessUnit.Express, null, null, null,
            PricingStrategyType.RateCard, null, null, null, null, null,
            false, null, null, null!));
    }

    private static void AssertInvalid(object request)
    {
        var errors = new List<ValidationResult>();
        Assert.False(Validator.TryValidateObject(
            request,
            new ValidationContext(request),
            errors,
            validateAllProperties: true));
    }
}

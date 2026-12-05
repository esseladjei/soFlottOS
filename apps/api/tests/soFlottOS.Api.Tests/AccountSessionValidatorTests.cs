using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using soFlottOS.Api.Common;
using soFlottOS.Api.Domain;
using soFlottOS.Api.Domain.Entities;
using soFlottOS.Api.Services.Security;
using Xunit;

namespace soFlottOS.Api.Tests;

public sealed class AccountSessionValidatorTests
{
    [Fact]
    public async Task LocalePreferenceIsUpdatedOnlyForSessionsThatAllowIt()
    {
        using var database = new EmailTestDatabase();
        var db = database.Context;
        var nonPersisting = new User
        {
            Email = "demo-admin@example.test", FullName = "Demo Admin", PasswordHash = "hash",
            Role = UserRole.Admin, PreferredLocale = "en"
        };
        var regular = new User
        {
            Email = "admin@example.test", FullName = "Admin", PasswordHash = "hash",
            Role = UserRole.Admin, PreferredLocale = "en"
        };
        db.Users.AddRange(nonPersisting, regular);
        await db.SaveChangesAsync();

        var context = new DefaultHttpContext();
        context.Request.Headers[MessageLocale.HeaderName] = "de";
        var validator = new AccountSessionValidator(db, new MessageLocale(new HttpContextAccessor { HttpContext = context }));

        Assert.True(await validator.IsCurrentAsync(Principal(nonPersisting, persistLocalePreference: false)));
        Assert.Equal("en", nonPersisting.PreferredLocale);
        Assert.True(await validator.IsCurrentAsync(Principal(regular)));
        Assert.Equal("de", regular.PreferredLocale);
    }

    private static ClaimsPrincipal Principal(User user, bool persistLocalePreference = true)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(AccountSessionValidator.PasswordVersionClaim, user.PasswordVersion.ToString())
        };
        if (!persistLocalePreference)
            claims.Add(new(AccountSessionValidator.PersistLocalePreferenceClaim, "false"));
        return new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
    }
}

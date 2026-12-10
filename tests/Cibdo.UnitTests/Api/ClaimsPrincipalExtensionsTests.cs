using System.Security.Claims;

using Cibdo.Api.Extensions;

using Microsoft.IdentityModel.JsonWebTokens;

namespace Cibdo.UnitTests.Api;

public class ClaimsPrincipalExtensionsTests
{
    [Fact]
    public void GetUserId_ValidSubClaim_ReturnsUserId()
    {
        var userId = Guid.CreateVersion7();
        var principal = CreatePrincipal(new Claim(JwtRegisteredClaimNames.Sub, userId.ToString()));

        Assert.Equal(userId, principal.GetUserId());
    }

    [Fact]
    public void GetUserId_NoSubClaim_ReturnsNull()
    {
        var principal = CreatePrincipal();

        Assert.Null(principal.GetUserId());
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-guid")]
    public void GetUserId_SubClaimIsNotAGuid_ReturnsNull(string sub)
    {
        var principal = CreatePrincipal(new Claim(JwtRegisteredClaimNames.Sub, sub));

        Assert.Null(principal.GetUserId());
    }

    private static ClaimsPrincipal CreatePrincipal(params Claim[] claims) =>
        new(new ClaimsIdentity(claims, "Test"));
}

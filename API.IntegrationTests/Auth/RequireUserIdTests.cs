namespace BackBase.API.IntegrationTests.Auth;

using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using BackBase.API.IntegrationTests.Fixtures;
using BackBase.API.IntegrationTests.Helpers;
using BackBase.Application.Constants;
using Microsoft.IdentityModel.Tokens;

/// <summary>
/// Verifies that any authenticated endpoint calling <c>User.RequireUserId()</c> returns a 401
/// ProblemDetails when the access token is signature-valid but lacks the <c>NameIdentifier</c>
/// claim.
///
/// Approach (Option B): mint a token directly via <see cref="JwtSecurityTokenHandler"/> using
/// the same secret/issuer/audience the test factory configures. The JWT bearer middleware
/// authenticates the request normally (valid signature/issuer/audience/lifetime), so execution
/// reaches the controller where <c>User.RequireUserId()</c> throws
/// <c>Application.Exceptions.AuthenticationException</c>, which the global exception handler
/// translates into a 401 problem+json response.
///
/// One representative endpoint is enough — the extension is a single shared code path used by
/// every controller action that needs the caller's user id.
/// </summary>
[Collection("Integration")]
[Trait("Category", "Integration")]
public sealed class RequireUserIdTests : IntegrationTestBase
{
    private const string ExpectedTitle = "Authentication Failed";
    private const string TraceIdExtensionKey = "traceId";

    public RequireUserIdTests(CustomWebApplicationFactory factory) : base(factory)
    {
    }

    [Fact]
    public async Task GetMyProfile_WhenTokenHasNoUserIdClaim_Returns401ProblemDetails()
    {
        // Arrange — forge a structurally-valid JWT that lacks ClaimTypes.NameIdentifier
        var tokenWithoutUserId = BuildTokenWithoutUserIdClaim();
        var client = Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", tokenWithoutUserId);

        // Act
        var response = await client.GetAsync(TestConstants.Urls.MyProfile);

        // Assert — status, content type, and ProblemDetails body
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);

        Assert.NotNull(response.Content.Headers.ContentType);
        Assert.StartsWith("application/problem+json", response.Content.Headers.ContentType!.MediaType, StringComparison.OrdinalIgnoreCase);

        var problem = await response.Content.ReadFromJsonAsync<ProblemDetailsResponse>(JsonOptions);
        Assert.NotNull(problem);
        Assert.Equal(ExpectedTitle, problem.Title);
        Assert.Equal(AuthErrorMessages.MissingOrInvalidUserIdClaim, problem.Detail);
        Assert.Equal((int)HttpStatusCode.Unauthorized, problem.Status);
        Assert.False(string.IsNullOrWhiteSpace(problem.TraceId), $"Expected '{TraceIdExtensionKey}' extension to be populated.");
    }

    private static string BuildTokenWithoutUserIdClaim()
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(CustomWebApplicationFactory.TestJwtSecret));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Deliberately omit ClaimTypes.NameIdentifier — that's the whole point of this test.
        var claims = new[]
        {
            new Claim(ClaimTypes.Email, "no-userid@t.co"),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        var token = new JwtSecurityToken(
            issuer: CustomWebApplicationFactory.TestJwtIssuer,
            audience: CustomWebApplicationFactory.TestJwtAudience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(5),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

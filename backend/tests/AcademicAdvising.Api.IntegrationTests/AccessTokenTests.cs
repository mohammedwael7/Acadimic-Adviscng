using System.Security.Claims;
using System.Text;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using AcademicAdvising.Api.IntegrationTests.Support;
using AcademicAdvising.Infrastructure.Tests.Support;
using static AcademicAdvising.Api.IntegrationTests.Support.HttpExtensions;

namespace AcademicAdvising.Api.IntegrationTests;

/// <summary>What the API accepts as proof of who is asking. The endpoint needs no database to refuse.</summary>
[Trait("Task", "T05.1")]
public sealed class AccessTokenTests(SqlServerFixture sql) : AuthTest(sql)
{
    private static readonly DateTime Soon = DateTime.UtcNow.AddMinutes(5);

    private static string Forge(
        string key = ApiHost.SigningKey, string issuer = "academic-advising-api",
        string audience = "academic-advising-web", DateTime? expires = null,
        string algorithm = SecurityAlgorithms.HmacSha256) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Subject = new ClaimsIdentity([new Claim("sub", "1"), new Claim("role", "Student")]),
            NotBefore = DateTime.UtcNow.AddHours(-1),
            Expires = expires ?? Soon,
            SigningCredentials = new(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), algorithm),
        });

    // The same helper makes a token that passes, so the refusals below come from the one thing that differs.
    [Fact]
    public async Task A_token_with_the_right_key_and_names_is_accepted() =>
        await RefusedAsync(SendAsync(HttpMethod.Get, "probe-students/0", Forge()), 404, "NOT_FOUND");

    public static TheoryData<string, string> BadTokens => new()
    {
        { "garbage", "not-a-token" },
        { "another key", Forge(key: new string('x', 64)) },
        { "another issuer", Forge(issuer: "someone-else") },
        { "another audience", Forge(audience: "another-site") },
        { "expired", Forge(expires: DateTime.UtcNow.AddMinutes(-1)) },
        { "another algorithm", Forge(key: ApiHost.SigningKey + ApiHost.SigningKey, algorithm: SecurityAlgorithms.HmacSha512) },
        { "unsigned", $"{Base64UrlEncoder.Encode("""{"alg":"none","typ":"JWT"}""")}.{Forge().Split('.')[1]}." },
    };

    [Theory]
    [MemberData(nameof(BadTokens), DisableDiscoveryEnumeration = true)]
    public async Task Any_other_token_is_refused_without_a_reason(string reason, string token)
    {
        Assert.NotEmpty(reason);
        var response = await SendAsync(HttpMethod.Get, "probe-students/me", token);

        Assert.Equal("Bearer", response.Headers.WwwAuthenticate.ToString());
        await response.ProblemAsync(401, "UNAUTHENTICATED");
    }

    [Fact]
    public async Task An_unknown_address_is_not_found_and_not_unauthenticated() =>
        await RefusedAsync(SendAsync(HttpMethod.Get, "nothing-here"), 404, "NOT_FOUND");

    [Theory]
    [InlineData("")]
    [InlineData("only-31-bytes-long-only-31-byte")]
    public void The_api_does_not_start_with_a_weak_key(string key)
    {
        using var host = new ApiHost().With("Jwt:SigningKey", key);

        var error = Assert.ThrowsAny<Exception>(() => host.Https());

        Assert.Contains("Jwt:SigningKey", error.ToString());
        Assert.DoesNotContain("only-31", error.ToString());
    }
}

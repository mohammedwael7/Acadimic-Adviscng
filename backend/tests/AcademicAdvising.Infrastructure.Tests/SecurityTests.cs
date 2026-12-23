using AcademicAdvising.Application.Common.Security;
using AcademicAdvising.Domain.Identity;
using AcademicAdvising.Infrastructure.Security;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.JsonWebTokens;

namespace AcademicAdvising.Infrastructure.Tests;

[Trait("Task", "T05.1")]
public sealed class SecurityTests
{
    private static readonly ServiceProvider Services = new ServiceCollection()
        .AddInfrastructure(new ConfigurationBuilder()
            .AddInMemoryCollection([new("Jwt:SigningKey", new string('k', 32))]).Build())
        .BuildServiceProvider();

    private readonly IPasswordHasher _hasher = Services.GetRequiredService<IPasswordHasher>();
    private readonly ITokenIssuer _tokens = Services.GetRequiredService<ITokenIssuer>();

    [Fact]
    public void A_password_matches_its_own_hash_only()
    {
        var hash = _hasher.Hash("secret");

        Assert.True(_hasher.Verify(hash, "secret"));
        Assert.False(_hasher.Verify(hash, "Secret"));
        Assert.DoesNotContain("secret", hash);
    }

    [Fact]
    public void Two_users_with_one_password_have_different_hashes() =>
        Assert.NotEqual(_hasher.Hash("secret"), _hasher.Hash("secret"));

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void An_access_token_holds_the_id_and_the_roles_and_no_personal_data(bool mustChange)
    {
        var user = User.CreateStaff("person@test.edu", "hash", "اسم", RoleName.AcademicAdvisor, DateTime.UtcNow);
        user.AssignRole(RoleName.ProgramCoordinator, DateTime.UtcNow);
        if (!mustChange)
        {
            user.ChangePassword("hash");
        }

        var issued = _tokens.IssueAccessToken(user);
        var token = new JsonWebToken(issued.Value);

        Assert.Equal(900, issued.ExpiresInSeconds);
        Assert.Equal(TimeSpan.FromMinutes(15), token.ValidTo - token.IssuedAt);
        Assert.Equal("HS256", token.Alg);
        Assert.Equal(["AcademicAdvisor", "ProgramCoordinator"],
            token.Claims.Where(c => c.Type == TokenClaims.Role).Select(c => c.Value).Order());
        string[] expected = ["aud", "exp", "iat", "iss", "nbf", "role", "sub"];
        Assert.Equal(mustChange ? [.. expected, TokenClaims.MustChangePassword] : expected,
            token.Claims.Select(c => c.Type).Distinct().OrderBy(t => t == TokenClaims.MustChangePassword).ThenBy(t => t));
    }

    [Fact]
    public void A_refresh_token_is_random_and_its_hash_can_be_found_again()
    {
        var (first, second) = (_tokens.CreateRefreshToken(), _tokens.CreateRefreshToken());

        Assert.NotEqual(first.Value, second.Value);
        Assert.NotEqual(first.Value, first.Hash);
        Assert.Equal(first.Hash, _tokens.HashRefreshToken(first.Value));
        Assert.True(first.Value.Length >= 43);
    }
}

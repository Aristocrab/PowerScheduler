using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using NodaTime;
using NodaTime.Testing;
using PowerScheduler.Application.Features.Auth;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Enums;
using PowerScheduler.WebApi.Infrastructure.Auth;
using Shouldly;

namespace PowerScheduler.Tests.Api;

public sealed class AuthInfrastructureTests
{
    private const string Key = "unit-test-signing-key-with-at-least-32-chars";

    [Fact]
    public void PasswordHasher_VerifiesCorrectPasswordOnly()
    {
        var hasher = new Pbkdf2PasswordHasher();

        var hash = hasher.Hash("S3cret-pass");

        hasher.Verify("S3cret-pass", hash).ShouldBeTrue();
        hasher.Verify("wrong", hash).ShouldBeFalse();
        hash.ShouldNotContain("S3cret-pass");
    }

    [Fact]
    public void PasswordHasher_ProducesDifferentHashesForSamePassword()
    {
        var hasher = new Pbkdf2PasswordHasher();

        hasher.Hash("same").ShouldNotBe(hasher.Hash("same"));
    }

    [Theory]
    [InlineData("")]
    [InlineData("garbage")]
    [InlineData("v1.abc.x.y")]
    [InlineData("v1.1000.!!!.!!!")]
    public void PasswordHasher_RejectsMalformedHashes(string hash)
    {
        new Pbkdf2PasswordHasher().Verify("x", hash).ShouldBeFalse();
    }

    [Fact]
    public void RefreshTokenGenerator_ProducesUniqueTokensAndStableHashes()
    {
        var a = RefreshTokenGenerator.Generate();
        var b = RefreshTokenGenerator.Generate();

        a.ShouldNotBe(b);
        RefreshTokenGenerator.Hash(a).ShouldBe(RefreshTokenGenerator.Hash(a));
        RefreshTokenGenerator.Hash(a).ShouldNotBe(RefreshTokenGenerator.Hash(b));
    }

    [Fact]
    public async Task JwtTokenProvider_CreatesTokenValidWithConfiguredKey()
    {
        var now = Instant.FromUtc(2026, 1, 1, 12, 0);
        var provider = new JwtTokenProvider(
            Options.Create(new JwtOptions { SigningKey = Key, AccessTokenMinutes = 15 }),
            new FakeClock(now));
        var user = User.Create("moderator", "hash", UserRole.Moderator);

        var token = provider.CreateAccessToken(user);

        token.ExpiresAt.ShouldBe(now + Duration.FromMinutes(15));

        var result = await new JsonWebTokenHandler().ValidateTokenAsync(
            token.Value,
            new TokenValidationParameters
            {
                ValidIssuer = "powerscheduler",
                ValidAudience = "powerscheduler",
                IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(Key)),
                ValidateLifetime = false,
                NameClaimType = JwtTokenProvider.NameClaim,
                RoleClaimType = JwtTokenProvider.RoleClaim
            });

        result.IsValid.ShouldBeTrue();
        result.ClaimsIdentity.Name.ShouldBe("moderator");
        result.ClaimsIdentity.IsAuthenticated.ShouldBeTrue();
        result.Claims[JwtTokenProvider.RoleClaim].ShouldBe(nameof(UserRole.Moderator));
        result.Claims[JwtRegisteredClaimNames.Sub].ShouldBe(user.Id.ToString());
    }
}

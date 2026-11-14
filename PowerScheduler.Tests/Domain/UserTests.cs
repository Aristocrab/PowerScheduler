using NodaTime;
using PowerScheduler.Domain.Entities;
using PowerScheduler.Domain.Entities.Shared;
using PowerScheduler.Domain.Enums;
using Shouldly;

namespace PowerScheduler.Tests.Domain;

public sealed class UserTests
{
    private static readonly Instant Now = Instant.FromUtc(2026, 1, 1, 12, 0);

    private static User NewUser() => User.Create("  Admin ", "hash", UserRole.Admin);

    [Fact]
    public void Create_NormalizesUsernameAndActivates()
    {
        var user = NewUser();

        user.Username.ShouldBe("admin");
        user.Role.ShouldBe(UserRole.Admin);
        user.IsActive.ShouldBeTrue();
    }

    [Theory]
    [InlineData("")]
    [InlineData("ab")]
    public void Create_WithInvalidUsername_Throws(string username)
    {
        Should.Throw<DomainException>(() => User.Create(username, "hash", UserRole.Moderator));
    }

    [Fact]
    public void Create_WithBlankHash_Throws()
    {
        Should.Throw<DomainException>(() => User.Create("moderator", " ", UserRole.Moderator));
    }

    [Fact]
    public void IssueRefreshToken_SetsExpiry()
    {
        var user = NewUser();

        var token = user.IssueRefreshToken("h1", Now, Duration.FromDays(14));

        token.ExpiresAt.ShouldBe(Now + Duration.FromDays(14));
        user.FindActiveRefreshToken("h1", Now).ShouldBe(token);
    }

    [Fact]
    public void FindActiveRefreshToken_ReturnsNullWhenExpired()
    {
        var user = NewUser();
        user.IssueRefreshToken("h1", Now, Duration.FromDays(1));

        user.FindActiveRefreshToken("h1", Now + Duration.FromDays(2)).ShouldBeNull();
    }

    [Fact]
    public void RevokeRefreshToken_MakesTokenInactive_AndSecondRevokeFails()
    {
        var user = NewUser();
        user.IssueRefreshToken("h1", Now, Duration.FromDays(1));

        user.RevokeRefreshToken("h1", Now).ShouldBeTrue();
        user.RevokeRefreshToken("h1", Now).ShouldBeFalse();
        user.FindActiveRefreshToken("h1", Now).ShouldBeNull();
    }

    [Fact]
    public void IssueRefreshToken_PrunesInactiveTokens()
    {
        var user = NewUser();
        user.IssueRefreshToken("h1", Now, Duration.FromDays(1));
        user.RevokeRefreshToken("h1", Now);

        user.IssueRefreshToken("h2", Now, Duration.FromDays(1));

        user.RefreshTokens.Select(t => t.TokenHash).ShouldBe(["h2"]);
    }

    [Fact]
    public void Deactivate_RevokesTokensAndBlocksNewOnes()
    {
        var user = NewUser();
        user.IssueRefreshToken("h1", Now, Duration.FromDays(1));

        user.Deactivate(Now);

        user.IsActive.ShouldBeFalse();
        user.FindActiveRefreshToken("h1", Now).ShouldBeNull();
        Should.Throw<DomainException>(() => user.IssueRefreshToken("h2", Now, Duration.FromDays(1)));
    }
}

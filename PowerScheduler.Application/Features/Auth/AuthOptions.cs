namespace PowerScheduler.Application.Features.Auth;

public sealed class AuthOptions
{
    public const string SectionName = "Auth";

    public int RefreshTokenDays { get; init; } = 14;
}

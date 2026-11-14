namespace PowerScheduler.Application.Features.Users.Dtos;

public sealed class CreateUserRequest
{
    public required string Username { get; init; }

    public required string Password { get; init; }
}

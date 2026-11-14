using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.Users.Dtos;
using PowerScheduler.Domain.Entities;

namespace PowerScheduler.Application.Features.Users.Validators;

public sealed class CreateUserRequestValidator : AbstractValidator<CreateUserRequest>
{
    public CreateUserRequestValidator(AppDbContext db)
    {
        RuleFor(x => x.Username)
            .NotEmpty()
            .Length(User.UsernameMinLength, User.UsernameMaxLength)
            .Matches("^[A-Za-z0-9._-]+$")
            .WithMessage("Username may contain only letters, digits, '.', '_' and '-'.")
            .MustAsync(async (username, cancellationToken) =>
            {
                var normalized = username.Trim().ToLowerInvariant();
                return !await db.Users.AnyAsync(u => u.Username == normalized, cancellationToken);
            })
            .WithMessage("Username is already taken.");

        RuleFor(x => x.Password)
            .NotEmpty()
            .MinimumLength(8)
            .MaximumLength(128);
    }
}

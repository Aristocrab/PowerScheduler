using FluentValidation;
using Microsoft.EntityFrameworkCore;
using PowerScheduler.Application.Database;
using PowerScheduler.Application.Features.PublicHolidays.Dtos;

namespace PowerScheduler.Application.Features.PublicHolidays.Validators;

public sealed class CreatePublicHolidayRequestValidator : AbstractValidator<CreatePublicHolidayRequest>
{
    public CreatePublicHolidayRequestValidator(AppDbContext db)
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.RegionId)
            .MustAsync((regionId, cancellationToken) =>
                db.Regions.AnyAsync(r => r.Id == regionId, cancellationToken))
            .When(x => x.RegionId is not null)
            .WithMessage("Region does not exist.");
    }
}

using FluentValidation;
using TicketingSystem.Services.Contracts;

namespace TicketingSystem.Api.Validation;

/// <summary>Правила перевірки даних майданчика (ті самі межі, що й обмеження CHECK у базі).</summary>
public sealed class VenueRequestValidator : AbstractValidator<VenueRequest>
{
    public VenueRequestValidator()
    {
        RuleFor(r => r.Name)
            .NotEmpty().WithMessage("Назва майданчика є обов'язковою.")
            .Length(2, 150).WithMessage("Назва має бути від 2 до 150 символів.");

        RuleFor(r => r.City)
            .NotEmpty().WithMessage("Місто є обов'язковим.")
            .Length(2, 100).WithMessage("Назва міста має бути від 2 до 100 символів.");

        RuleFor(r => r.Seats)
            .InclusiveBetween(1, 100_000).WithMessage("Місткість має бути від 1 до 100000.");
    }
}

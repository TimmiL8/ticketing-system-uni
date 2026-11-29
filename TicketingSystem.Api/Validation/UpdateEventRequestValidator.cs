using FluentValidation;
using TicketingSystem.Services.Contracts;

namespace TicketingSystem.Api.Validation;

/// <summary>Правила перевірки запиту на повне оновлення заходу.</summary>
public sealed class UpdateEventRequestValidator : AbstractValidator<UpdateEventRequest>
{
    public UpdateEventRequestValidator(TimeProvider clock)
    {
        RuleFor(r => r.Title)
            .NotEmpty().WithMessage("Назва заходу є обов'язковою.")
            .Length(5, 150).WithMessage("Назва має бути від 5 до 150 символів.");

        RuleFor(r => r.VenueId)
            .GreaterThan(0).WithMessage("Потрібно вказати майданчик (VenueId з GET /api/venues).");

        RuleFor(r => r.Category)
            .NotNull().WithMessage("Тип заходу є обов'язковим.")
            .IsInEnum().WithMessage("Вказано недопустимий тип заходу.");

        RuleFor(r => r.StartsAt)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Дата початку є обов'язковою.")
            .Must(d => d > clock.GetLocalNow().DateTime).WithMessage("Дата початку має бути в майбутньому.");

        RuleFor(r => r.BasePrice)
            .InclusiveBetween(0m, 100_000m).WithMessage("Ціна квитка має бути від 0 до 100000 грн.");

    }
}

using FluentValidation;
using TicketingSystem.Domain.Enums;
using TicketingSystem.Services.Contracts;

namespace TicketingSystem.Api.Validation;

/// <summary>Правила перевірки запиту на створення заходу.</summary>
public sealed class CreateEventRequestValidator : AbstractValidator<CreateEventRequest>
{
    public CreateEventRequestValidator(TimeProvider clock)
    {
        RuleFor(r => r.Title)
            .NotEmpty().WithMessage("Назва заходу є обов'язковою.")
            .Length(5, 150).WithMessage("Назва має бути від 5 до 150 символів.");

        RuleFor(r => r.VenueId)
            .GreaterThan(0).WithMessage("Потрібно вказати майданчик (VenueId з GET /api/venues).");

        RuleFor(r => r.Category)
            .IsInEnum().WithMessage("Вказано недопустимий тип заходу.");

        RuleFor(r => r.StartsAt)
            .Cascade(CascadeMode.Stop)
            .NotNull().WithMessage("Дата початку є обов'язковою.")
            .Must(d => d > clock.GetLocalNow().DateTime).WithMessage("Дата початку має бути в майбутньому.")
            .Must(d => d <= clock.GetLocalNow().DateTime.AddYears(2))
                .WithMessage("Захід можна запланувати не далі ніж на 2 роки вперед.");

        RuleFor(r => r.Capacity)
            .InclusiveBetween(1, 100_000).WithMessage("Кількість місць має бути від 1 до 100000.");

        RuleFor(r => r.BasePrice)
            .InclusiveBetween(0m, 100_000m).WithMessage("Ціна квитка має бути від 0 до 100000 грн.");

        // Правило, що залежить від кількох полів
        RuleFor(r => r.Capacity)
            .GreaterThanOrEqualTo(50)
            .When(r => r.Category == EventCategory.Festival && r.Capacity >= 1)
            .WithMessage("Для фестивалю потрібно щонайменше 50 місць.");
    }
}

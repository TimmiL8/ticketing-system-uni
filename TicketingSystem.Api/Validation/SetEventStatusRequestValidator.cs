using FluentValidation;
using TicketingSystem.Domain.Enums;
using TicketingSystem.Services.Contracts;

namespace TicketingSystem.Api.Validation;

/// <summary>Правила перевірки запиту на зміну стану заходу.</summary>
public sealed class SetEventStatusRequestValidator : AbstractValidator<SetEventStatusRequest>
{
    // Draft і SoldOut система встановлює сама, вручну їх задати не можна
    private static readonly EventStatus[] AllowedStatuses =
    {
        EventStatus.OnSale,
        EventStatus.Cancelled,
        EventStatus.Completed
    };

    public SetEventStatusRequestValidator()
    {
        RuleFor(r => r.Status)
            .NotNull().WithMessage("Стан заходу є обов'язковим.")
            .Must(s => s is null || AllowedStatuses.Contains(s.Value))
            .WithMessage("Можна встановити лише стани OnSale, Cancelled або Completed.");
    }
}

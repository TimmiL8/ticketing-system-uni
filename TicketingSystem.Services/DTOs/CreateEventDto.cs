using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using TicketingSystem.Domain.Enums;

namespace TicketingSystem.Services.DTOs;

/// <summary>
/// Дані, які організатор надсилає для створення нового заходу.
/// Id, статус і список квитків задає сама система.
/// </summary>
public class CreateEventDto : IValidatableObject
{
    [Required(ErrorMessage = "Назва заходу є обов'язковою")]
    [StringLength(
        150,
        MinimumLength = 5,
        ErrorMessage = "Назва має бути від 5 до 150 символів")]
    public string Title { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Потрібно вказати майданчик (VenueId)")]
    public int VenueId { get; set; }

    [JsonConverter(typeof(JsonStringEnumConverter))]
    public EventCategory Category { get; set; } = EventCategory.Concert;

    [Required(ErrorMessage = "Дата початку є обов'язковою")]
    public DateTime? StartsAt { get; set; }

    [Range(
        1,
        100_000,
        ErrorMessage = "Кількість місць має бути від 1 до 100000")]
    public int Capacity { get; set; }

    [Range(
        typeof(decimal),
        "0",
        "100000",
        ErrorMessage = "Ціна квитка має бути від 0 до 100000 грн")]
    public decimal BasePrice { get; set; }

    /// <summary>
    /// Правило, яке не можна описати одним атрибутом:
    /// захід не може починатися в минулому.
    /// </summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartsAt is not null && StartsAt.Value <= DateTime.Now)
        {
            yield return new ValidationResult(
                "Дата початку має бути в майбутньому",
                new[] { nameof(StartsAt) });
        }
    }
}

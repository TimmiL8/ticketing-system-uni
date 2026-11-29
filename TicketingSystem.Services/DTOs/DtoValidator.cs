using System.ComponentModel.DataAnnotations;

namespace TicketingSystem.Services.DTOs;

/// <summary>
/// Запуск перевірок Data Annotations (і IValidatableObject) для будь-якого DTO.
/// Один і той самий код використовують і клієнт, і сервер.
/// </summary>
public static class DtoValidator
{
    public static List<ValidationResult> Validate(object dto)
    {
        var errors = new List<ValidationResult>();
        Validator.TryValidateObject(dto, new ValidationContext(dto), errors, validateAllProperties: true);
        return errors;
    }
}

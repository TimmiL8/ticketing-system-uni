using System.ComponentModel.DataAnnotations;

namespace TicketingSystem.Services.DTOs;

/// <summary>
/// Дані для купівлі квитка. Ідентифікатор заходу передається в адресі запиту.
/// </summary>
public class PurchaseTicketDto
{
    [Required(ErrorMessage = "Номер місця є обов'язковим")]
    [RegularExpression(
        @"^([A-Z]|R\d+)-\d{1,3}$",
        ErrorMessage = "Номер місця має формат «Ряд-Місце», наприклад A-12")]
    public string SeatNumber { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-mail покупця є обов'язковим")]
    [EmailAddress(ErrorMessage = "Некоректний e-mail")]
    public string Email { get; set; } = string.Empty;
}

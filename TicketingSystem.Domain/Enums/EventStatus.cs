namespace TicketingSystem.Domain.Enums;

/// <summary>Стан заходу в системі дистрибуції квитків.</summary>
public enum EventStatus
{
    Draft,      // Захід створено, продаж ще не відкрито
    OnSale,     // Квитки продаються
    SoldOut,    // Усі квитки розпродано
    Cancelled,  // Захід скасовано організатором
    Completed   // Захід уже відбувся
}

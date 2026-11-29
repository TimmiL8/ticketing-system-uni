namespace TicketingSystem.Domain.Enums;

/// <summary>Стан окремого квитка.</summary>
public enum TicketStatus
{
    Available,  // Місце вільне
    Reserved,   // Тимчасово заброньовано
    Sold,       // Продано
    Used,       // Використано на вході
    Refunded    // Кошти повернено
}

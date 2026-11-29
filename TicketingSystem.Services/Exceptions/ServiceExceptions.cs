namespace TicketingSystem.Services.Exceptions;

/// <summary>Ресурс із заданим ідентифікатором не знайдено.</summary>
public class ResourceNotFoundException : Exception
{
    public ResourceNotFoundException(string message) : base(message) { }
}

/// <summary>Захід із заданим Id не знайдено.</summary>
public class EventNotFoundException : ResourceNotFoundException
{
    public Guid EventId { get; }

    public EventNotFoundException(Guid id) : base($"Захід з Id {id} не знайдено.") => EventId = id;
}

/// <summary>Майданчик із заданим Id не знайдено.</summary>
public class VenueNotFoundException : ResourceNotFoundException
{
    public VenueNotFoundException(int id) : base($"Майданчик з Id {id} не знайдено.") { }
}

/// <summary>Порушено бізнес-правило (наприклад, продаж уже закрито).</summary>
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>Вхідний DTO не пройшов валідацію.</summary>
public class ValidationFailedException : Exception
{
    public IDictionary<string, string[]> Errors { get; }

    public ValidationFailedException(IDictionary<string, string[]> errors)
        : base("Дані не пройшли перевірку.") => Errors = errors;

    public ValidationFailedException(string field, string message)
        : this(new Dictionary<string, string[]> { [field] = new[] { message } }) { }
}

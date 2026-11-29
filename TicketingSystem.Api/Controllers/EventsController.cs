using Microsoft.AspNetCore.Mvc;
using TicketingSystem.Api.Security;
using TicketingSystem.Services.Contracts;
using TicketingSystem.Services.DTOs;
using TicketingSystem.Services.Interfaces;

namespace TicketingSystem.Api.Controllers;

/// <summary>
/// Керування заходами: перегляд, створення, зміна, зміна стану, видалення та продаж квитків.
/// Валідацію запитів виконує глобальний FluentValidationFilter, а винятки – ExceptionHandlingMiddleware,
/// тому методи контролера не містять блоків try-catch.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;

    public EventsController(IEventService eventService)
    {
        _eventService = eventService;
    }

    /// <summary>
    /// Повертає список заходів. Якщо задано параметр name – фільтрує за назвою без урахування регістру.
    /// </summary>
    /// <param name="name">Частина назви заходу, наприклад «концерт».</param>
    /// <returns>Список заходів (порожній, якщо збігів немає).</returns>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<EventResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<EventResponseDto>>> GetAll([FromQuery] string? name)
    {
        var events = await _eventService.SearchEventsAsync(name ?? string.Empty);
        return Ok(events);
    }

    /// <summary>
    /// Повертає захід за унікальним ідентифікатором.
    /// </summary>
    /// <param name="id">Ідентифікатор заходу (GUID).</param>
    /// <response code="200">Захід знайдено.</response>
    /// <response code="404">Заходу з таким Id немає.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(EventResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EventResponseDto>> GetById(Guid id)
    {
        var ev = await _eventService.GetEventDetailsAsync(id);
        if (ev is null)
        {
            return NotFound();
        }
        return Ok(ev);
    }

    /// <summary>
    /// Створює новий захід. Продаж відкривається автоматично, якщо до заходу менше 180 днів.
    /// </summary>
    /// <param name="request">Дані нового заходу у форматі JSON.</param>
    /// <response code="201">Захід створено; заголовок Location містить адресу ресурсу.</response>
    /// <response code="400">Дані не пройшли валідацію.</response>
    /// <response code="409">Порушено бізнес-правило (наприклад, майданчик зайнятий).</response>
    [HttpPost]
    [ProducesResponseType(typeof(EventResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EventResponseDto>> Create([FromBody] CreateEventRequest request)
    {
        var created = await _eventService.CreateEventAsync(new CreateEventDto
        {
            Title = request.Title,
            VenueId = request.VenueId,
            Category = request.Category,
            StartsAt = request.StartsAt,
            Capacity = request.Capacity,
            BasePrice = request.BasePrice
        });
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Повністю оновлює редаговані дані заходу (назва, майданчик, тип, дата, ціна).
    /// </summary>
    /// <param name="id">Ідентифікатор заходу.</param>
    /// <param name="request">Повний набір редагованих полів.</param>
    /// <response code="200">Захід оновлено, повертається новий стан.</response>
    /// <response code="400">Дані не пройшли валідацію.</response>
    /// <response code="404">Заходу з таким Id немає.</response>
    /// <response code="409">Захід скасовано/завершено або майданчик зайнятий.</response>
    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(EventResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<EventResponseDto>> Update(Guid id, [FromBody] UpdateEventRequest request)
    {
        var updated = await _eventService.UpdateEventAsync(id, new UpdateEventDto
        {
            Title = request.Title,
            VenueId = request.VenueId,
            Category = request.Category!.Value,
            StartsAt = request.StartsAt!.Value,
            BasePrice = request.BasePrice
        });
        if (updated is null)
        {
            return NotFound();
        }
        return Ok(updated);
    }

    /// <summary>
    /// Змінює стан заходу: відкриває продаж, скасовує або завершує його.
    /// Передається бажаний стан, тому повторний запит не змінює результату.
    /// </summary>
    /// <param name="id">Ідентифікатор заходу.</param>
    /// <param name="request">Об'єкт з бажаним станом (Status).</param>
    /// <returns>204 No Content у разі успіху.</returns>
    /// <response code="204">Стан встановлено.</response>
    /// <response code="401">Відсутній або невірний заголовок X-Api-Key.</response>
    /// <response code="404">Заходу з таким Id немає.</response>
    /// <response code="409">Перехід у цей стан неможливий.</response>
    [HttpPatch("{id:guid}/status")]
    [AdminKey]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SetStatus(Guid id, [FromBody] SetEventStatusRequest request)
    {
        var result = await _eventService.SetEventStatusAsync(id, request.Status!.Value);
        if (!result)
        {
            return NotFound();
        }
        return NoContent();
    }

    /// <summary>
    /// Видаляє захід зі сховища.
    /// </summary>
    /// <param name="id">Ідентифікатор заходу.</param>
    /// <response code="204">Захід видалено.</response>
    /// <response code="404">Заходу з таким Id немає.</response>
    /// <response code="401">Відсутній або невірний заголовок X-Api-Key.</response>
    /// <response code="409">На захід продано квитки, і його не скасовано.</response>
    [HttpDelete("{id:guid}")]
    [AdminKey]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(Guid id)
    {
        var deleted = await _eventService.DeleteEventAsync(id);
        if (!deleted)
        {
            return NotFound();
        }
        return NoContent();
    }

    /// <summary>
    /// Повертає квитки заходу.
    /// </summary>
    /// <param name="id">Ідентифікатор заходу.</param>
    [HttpGet("{id:guid}/tickets")]
    [ProducesResponseType(typeof(IEnumerable<TicketResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IEnumerable<TicketResponseDto>>> GetTickets(Guid id)
    {
        var tickets = await _eventService.GetTicketsAsync(id);
        if (tickets is null)
        {
            return NotFound();
        }
        return Ok(tickets);
    }

    /// <summary>
    /// Продає квиток на вказане місце.
    /// </summary>
    /// <param name="id">Ідентифікатор заходу.</param>
    /// <param name="request">Місце та e-mail покупця.</param>
    /// <response code="200">Квиток продано.</response>
    /// <response code="404">Заходу з таким Id немає.</response>
    /// <response code="409">Місце зайняте або продаж закрито.</response>
    [HttpPost("{id:guid}/tickets")]
    [ProducesResponseType(typeof(TicketResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketResponseDto>> BuyTicket(Guid id, [FromBody] PurchaseTicketDto request)
    {
        return Ok(await _eventService.SellTicketAsync(id, request));
    }
}

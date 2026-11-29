using Microsoft.AspNetCore.Mvc;
using TicketingSystem.Api.Security;
using TicketingSystem.Services.Contracts;
using TicketingSystem.Services.DTOs;
using TicketingSystem.Services.Interfaces;

namespace TicketingSystem.Api.Controllers;

/// <summary>
/// Майданчики (місця проведення заходів) зі статистикою, яку рахує база даних.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class VenuesController : ControllerBase
{
    private readonly IVenueService _venueService;

    public VenuesController(IVenueService venueService)
    {
        _venueService = venueService;
    }

    /// <summary>Повертає всі майданчики з кількістю заходів і проданих квитків.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<VenueResponseDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<VenueResponseDto>>> GetAll() =>
        Ok(await _venueService.GetAllAsync());

    /// <summary>Повертає майданчик за ідентифікатором.</summary>
    /// <param name="id">Ідентифікатор майданчика.</param>
    /// <response code="200">Майданчик знайдено.</response>
    /// <response code="404">Майданчика з таким Id немає.</response>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(VenueResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<VenueResponseDto>> GetById(int id)
    {
        var venue = await _venueService.GetAsync(id);
        if (venue is null)
        {
            return NotFound();
        }
        return Ok(venue);
    }

    /// <summary>Створює майданчик. Пара «назва + місто» має бути унікальною.</summary>
    /// <param name="request">Назва, місто та місткість.</param>
    /// <response code="201">Майданчик створено; Id згенерувала база даних.</response>
    /// <response code="400">Дані не пройшли валідацію.</response>
    /// <response code="409">Такий майданчик уже існує (обмеження UNIQUE).</response>
    [HttpPost]
    [ProducesResponseType(typeof(VenueResponseDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VenueResponseDto>> Create([FromBody] VenueRequest request)
    {
        var created = await _venueService.CreateAsync(request);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>Оновлює майданчик.</summary>
    /// <param name="id">Ідентифікатор майданчика.</param>
    /// <param name="request">Нові назва, місто та місткість.</param>
    /// <response code="200">Майданчик оновлено.</response>
    /// <response code="404">Майданчика з таким Id немає.</response>
    /// <response code="409">Місткість менша за кількість місць наявного заходу або дублікат назви.</response>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(VenueResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<VenueResponseDto>> Update(int id, [FromBody] VenueRequest request)
    {
        var updated = await _venueService.UpdateAsync(id, request);
        if (updated is null)
        {
            return NotFound();
        }
        return Ok(updated);
    }

    /// <summary>Видаляє майданчик. Майданчик із заходами видалити не дасть база даних.</summary>
    /// <param name="id">Ідентифікатор майданчика.</param>
    /// <response code="204">Майданчик видалено.</response>
    /// <response code="401">Відсутній або невірний заголовок X-Api-Key.</response>
    /// <response code="404">Майданчика з таким Id немає.</response>
    /// <response code="409">На майданчику є заходи (обмеження FOREIGN KEY).</response>
    [HttpDelete("{id:int}")]
    [AdminKey]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Delete(int id)
    {
        var deleted = await _venueService.DeleteAsync(id);
        if (!deleted)
        {
            return NotFound();
        }
        return NoContent();
    }
}

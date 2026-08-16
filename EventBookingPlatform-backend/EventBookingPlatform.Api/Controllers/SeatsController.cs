using EventBookingPlatform.Api.DTOs.Seats;
using EventBookingPlatform.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBookingPlatform.Api.Controllers;

[ApiController]
[Route("api/events/{eventId:guid}/seats")]
[Authorize]
public class SeatsController : ControllerBase
{
    private readonly IEventService _eventService;

    public SeatsController(IEventService eventService)
    {
        _eventService = eventService;
    }

    /// <summary>List seats for an event, optionally filtered to only Available ones.</summary>
    [HttpGet]
    public async Task<ActionResult<List<SeatResponse>>> GetSeats(Guid eventId, [FromQuery] bool onlyAvailable = false)
    {
        var detail = await _eventService.GetEventDetailAsync(eventId);
        var seats = onlyAvailable
            ? detail.Seats.Where(s => s.Status == Models.SeatStatus.Available).ToList()
            : detail.Seats;

        return Ok(seats);
    }
}

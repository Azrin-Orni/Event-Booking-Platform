using System.Security.Claims;
using EventBookingPlatform.Api.DTOs.Events;
using EventBookingPlatform.Api.Models;
using EventBookingPlatform.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBookingPlatform.Api.Controllers;

[ApiController]
[Route("api/events")]
[Authorize]
public class EventsController : ControllerBase
{
    private readonly IEventService _eventService;

    public EventsController(IEventService eventService)
    {
        _eventService = eventService;
    }

    /// <summary>Organizer-only: create an event along with its seat layout.</summary>
    [HttpPost]
    [Authorize(Roles = nameof(UserRole.Organizer))]
    public async Task<ActionResult<EventSummaryResponse>> CreateEvent([FromBody] CreateEventRequest request)
    {
        var organizerId = GetUserId();
        var result = await _eventService.CreateEventAsync(organizerId, request);
        return CreatedAtAction(nameof(GetEvent), new { eventId = result.Id }, result);
    }

    /// <summary>Any authenticated user: list events.</summary>
    [HttpGet]
    public async Task<ActionResult<List<EventSummaryResponse>>> GetEvents()
    {
        return Ok(await _eventService.GetEventsAsync());
    }

    /// <summary>Any authenticated user: event details including seat map.</summary>
    [HttpGet("{eventId:guid}")]
    public async Task<ActionResult<EventDetailResponse>> GetEvent(Guid eventId)
    {
        return Ok(await _eventService.GetEventDetailAsync(eventId));
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? User.FindFirstValue("sub")
            ?? throw new UnauthorizedAccessException());
}

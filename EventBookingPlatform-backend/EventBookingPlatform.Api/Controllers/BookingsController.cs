using System.Security.Claims;
using EventBookingPlatform.Api.DTOs.Bookings;
using EventBookingPlatform.Api.Models;
using EventBookingPlatform.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EventBookingPlatform.Api.Controllers;

[ApiController]
[Route("api/bookings")]
[Authorize(Roles = nameof(UserRole.Attendee))]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;

    public BookingsController(IBookingService bookingService)
    {
        _bookingService = bookingService;
    }

    /// <summary>
    /// Attendee-only: place a temporary hold on a seat. Two simultaneous calls
    /// for the same seat will race here — exactly one succeeds (200), the other
    /// gets 409 Conflict, enforced by EF Core optimistic concurrency.
    /// </summary>
    [HttpPost("hold")]
    public async Task<ActionResult<BookingResponse>> HoldSeat([FromBody] HoldSeatRequest request)
    {
        var result = await _bookingService.HoldSeatAsync(GetUserId(), request.SeatId);
        return Ok(result);
    }

    /// <summary>Attendee-only: convert your own active hold into a confirmed booking.</summary>
    [HttpPost("{bookingId:guid}/confirm")]
    public async Task<ActionResult<BookingResponse>> ConfirmBooking(Guid bookingId)
    {
        var result = await _bookingService.ConfirmBookingAsync(GetUserId(), bookingId);
        return Ok(result);
    }

    /// <summary>Attendee-only: list your own bookings/holds.</summary>
    [HttpGet("mine")]
    public async Task<ActionResult<List<BookingResponse>>> GetMyBookings()
    {
        return Ok(await _bookingService.GetMyBookingsAsync(GetUserId()));
    }

    private Guid GetUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedAccessException());
}

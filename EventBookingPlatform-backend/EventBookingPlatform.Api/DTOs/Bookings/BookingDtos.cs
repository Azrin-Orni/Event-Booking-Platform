using EventBookingPlatform.Api.Models;

namespace EventBookingPlatform.Api.DTOs.Bookings;

public class HoldSeatRequest
{
    public Guid SeatId { get; set; }
}

public class BookingResponse
{
    public Guid Id { get; set; }
    public Guid SeatId { get; set; }
    public string SeatLabel { get; set; } = string.Empty;
    public Guid EventId { get; set; }
    public string EventName { get; set; } = string.Empty;
    public BookingStatus Status { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? HoldExpiresAtUtc { get; set; }
    public DateTime? ConfirmedAtUtc { get; set; }
}

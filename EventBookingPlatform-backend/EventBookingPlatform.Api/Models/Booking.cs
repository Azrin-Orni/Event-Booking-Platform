namespace EventBookingPlatform.Api.Models;

public class Booking
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid SeatId { get; set; }
    public Seat? Seat { get; set; }

    public Guid UserId { get; set; }
    public User? User { get; set; }

    public BookingStatus Status { get; set; } = BookingStatus.Hold;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ConfirmedAtUtc { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
}

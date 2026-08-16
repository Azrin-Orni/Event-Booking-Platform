using EventBookingPlatform.Api.Models;

namespace EventBookingPlatform.Api.DTOs.Seats;

public class SeatResponse
{
    public Guid Id { get; set; }
    public string RowLabel { get; set; } = string.Empty;
    public int SeatNumber { get; set; }
    public SeatStatus Status { get; set; }
    public DateTime? HoldExpiresAtUtc { get; set; }
}

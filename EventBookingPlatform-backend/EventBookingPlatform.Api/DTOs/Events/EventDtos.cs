using System.ComponentModel.DataAnnotations;

namespace EventBookingPlatform.Api.DTOs.Events;

public class SeatLayoutRequest
{
    [Required]
    public string RowLabel { get; set; } = string.Empty;

    [Range(1, 1000)]
    public int SeatCount { get; set; }
}

public class CreateEventRequest
{
    [Required, MinLength(2)]
    public string Name { get; set; } = string.Empty;

    [Required]
    public string Venue { get; set; } = string.Empty;

    [Required]
    public DateTime EventDateUtc { get; set; }

    // e.g. [{ "rowLabel": "A", "seatCount": 10 }, { "rowLabel": "B", "seatCount": 10 }]
    [Required, MinLength(1)]
    public List<SeatLayoutRequest> SeatRows { get; set; } = new();
}

public class EventSummaryResponse
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public DateTime EventDateUtc { get; set; }
    public int TotalSeats { get; set; }
    public int AvailableSeats { get; set; }
}

public class EventDetailResponse : EventSummaryResponse
{
    public List<Seats.SeatResponse> Seats { get; set; } = new();
}

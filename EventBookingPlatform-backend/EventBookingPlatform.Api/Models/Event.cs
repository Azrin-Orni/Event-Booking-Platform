namespace EventBookingPlatform.Api.Models;

public class Event
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public string Venue { get; set; } = string.Empty;
    public DateTime EventDateUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid OrganizerId { get; set; }
    public User? Organizer { get; set; }

    public ICollection<Seat> Seats { get; set; } = new List<Seat>();
}

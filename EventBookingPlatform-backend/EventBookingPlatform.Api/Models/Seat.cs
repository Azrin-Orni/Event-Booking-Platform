namespace EventBookingPlatform.Api.Models;

public class Seat
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public Guid EventId { get; set; }
    public Event? Event { get; set; }

    public string RowLabel { get; set; } = string.Empty;
    public int SeatNumber { get; set; }

    public SeatStatus Status { get; set; } = SeatStatus.Available;

    // Who currently holds it, and when that hold expires. Both null when Available.
    public Guid? HeldByUserId { get; set; }
    public DateTime? HoldExpiresAtUtc { get; set; }

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();

    // EF Core optimistic concurrency token (see AppDbContext.OnModelCreating and
    // AppDbContext.SaveChangesAsync). Every UPDATE EF issues includes
    // "WHERE ... AND RowVersion = @originalRowVersion"; if another transaction
    // already changed the row, zero rows match and EF throws
    // DbUpdateConcurrencyException. AppDbContext bumps this value automatically
    // whenever a Seat is modified, so callers never touch it directly.
    public int RowVersion { get; set; }
}

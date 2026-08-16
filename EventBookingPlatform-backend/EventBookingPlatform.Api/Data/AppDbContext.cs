using EventBookingPlatform.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace EventBookingPlatform.Api.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<User> Users => Set<User>();
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Seat> Seats => Set<Seat>();
    public DbSet<Booking> Bookings => Set<Booking>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // --- User ---
        modelBuilder.Entity<User>(b =>
        {
            b.HasIndex(u => u.Email).IsUnique();
            b.Property(u => u.Role).HasConversion<string>();
        });

        // --- Event ---
        modelBuilder.Entity<Event>(b =>
        {
            b.HasOne(e => e.Organizer)
                .WithMany(u => u.OrganizedEvents)
                .HasForeignKey(e => e.OrganizerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // --- Seat ---
        modelBuilder.Entity<Seat>(b =>
        {
            b.HasOne(s => s.Event)
                .WithMany(e => e.Seats)
                .HasForeignKey(s => s.EventId)
                .OnDelete(DeleteBehavior.Cascade);

            b.Property(s => s.Status).HasConversion<string>();

            // No two seats in the same event share a row+number.
            b.HasIndex(s => new { s.EventId, s.RowLabel, s.SeatNumber }).IsUnique();

            // THE key line for this whole project: mark RowVersion as a
            // concurrency token. EF Core now includes it in every UPDATE's WHERE
            // clause ("... AND RowVersion = @original") and throws
            // DbUpdateConcurrencyException if zero rows match — i.e. someone
            // else already changed this seat since we read it. We manage the
            // actual increment ourselves in SaveChangesAsync below (a plain int
            // column works identically on Postgres, SQLite, and EF's InMemory
            // provider, which keeps this behavior easy to unit test).
            b.Property(s => s.RowVersion)
                .IsConcurrencyToken();
        });

        // --- Booking ---
        modelBuilder.Entity<Booking>(b =>
        {
            b.HasOne(bk => bk.Seat)
                .WithMany(s => s.Bookings)
                .HasForeignKey(bk => bk.SeatId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasOne(bk => bk.User)
                .WithMany(u => u.Bookings)
                .HasForeignKey(bk => bk.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            b.Property(bk => bk.Status).HasConversion<string>();
        });
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        BumpSeatRowVersions();
        return await base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        BumpSeatRowVersions();
        return base.SaveChanges();
    }

    // Every time a Seat is about to be UPDATEd, increment its RowVersion. EF has
    // already captured the *original* RowVersion (from when the entity was
    // queried) to use in the WHERE clause — this only changes the *new* value
    // being written. If two contexts loaded the same seat (same original
    // RowVersion) and both try to save, the second one's WHERE clause will no
    // longer match anything, because the first save already advanced it here.
    private void BumpSeatRowVersions()
    {
        foreach (var entry in ChangeTracker.Entries<Seat>())
        {
            if (entry.State == EntityState.Modified)
            {
                entry.Entity.RowVersion += 1;
            }
        }
    }
}

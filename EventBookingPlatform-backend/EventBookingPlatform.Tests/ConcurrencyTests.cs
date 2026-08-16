using EventBookingPlatform.Api.Common;
using EventBookingPlatform.Api.Data;
using EventBookingPlatform.Api.Models;
using EventBookingPlatform.Api.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Xunit;

namespace EventBookingPlatform.Tests;

// These tests use EF Core's InMemory provider purely so they run fast with no
// external database. The InMemory provider still fully enforces the
// IsConcurrencyToken() check configured in AppDbContext (that check is core
// EF Core behavior, not something specific to relational providers) — so a
// DbUpdateConcurrencyException raised here is proof of the same mechanism that
// runs against real Postgres, not a stand-in for it.
public class ConcurrencyTests
{
    private static AppDbContext NewContext(string dbName) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options);

    private static BookingService NewBookingService(AppDbContext ctx) =>
        new(ctx, Options.Create(new SeatHoldSettings { HoldDurationMinutes = 5 }));

    private static (Guid seatId, Guid attendee1Id, Guid attendee2Id) SeedEventWithOneSeat(string dbName)
    {
        using var ctx = NewContext(dbName);

        var organizer = new User { Name = "Org", Email = "org@test.com", PasswordHash = "x", Role = UserRole.Organizer };
        var attendee1 = new User { Name = "Att1", Email = "att1@test.com", PasswordHash = "x", Role = UserRole.Attendee };
        var attendee2 = new User { Name = "Att2", Email = "att2@test.com", PasswordHash = "x", Role = UserRole.Attendee };

        var ev = new Event { Name = "Concert", Venue = "Arena", EventDateUtc = DateTime.UtcNow.AddDays(30), OrganizerId = organizer.Id };
        var seat = new Seat { EventId = ev.Id, RowLabel = "A", SeatNumber = 1, Status = SeatStatus.Available };
        ev.Seats.Add(seat);

        ctx.AddRange(organizer, attendee1, attendee2, ev);
        ctx.SaveChanges();

        return (seat.Id, attendee1.Id, attendee2.Id);
    }

    [Fact]
    public async Task HoldSeat_SecondWriterHoldingStaleData_GetsConflictFromEfConcurrencyCheck()
    {
        // Arrange: one seat, two independent DbContexts — standing in for two
        // separate concurrent HTTP requests, each with their own request-scoped context.
        var dbName = Guid.NewGuid().ToString();
        var (seatId, attendee1Id, attendee2Id) = SeedEventWithOneSeat(dbName);

        await using var ctx1 = NewContext(dbName);
        await using var ctx2 = NewContext(dbName);

        // Both "requests" read the seat while it's still Available — this is the race window.
        _ = await ctx1.Seats.FirstAsync(s => s.Id == seatId);
        _ = await ctx2.Seats.FirstAsync(s => s.Id == seatId);

        var service1 = NewBookingService(ctx1);
        var service2 = NewBookingService(ctx2);

        // Act: request 1 wins the race and commits first.
        var winningBooking = await service1.HoldSeatAsync(attendee1Id, seatId);

        // Request 2 is still working off the stale (pre-hold) copy it read earlier.
        var loserException = await Assert.ThrowsAsync<ConflictException>(
            () => service2.HoldSeatAsync(attendee2Id, seatId));

        // Assert
        Assert.Equal(BookingStatus.Hold, winningBooking.Status);
        Assert.Contains("just taken", loserException.Message, StringComparison.OrdinalIgnoreCase);

        await using var verifyCtx = NewContext(dbName);
        var finalSeat = await verifyCtx.Seats.FirstAsync(s => s.Id == seatId);
        Assert.Equal(SeatStatus.Held, finalSeat.Status);
        Assert.Equal(attendee1Id, finalSeat.HeldByUserId);
    }

    [Fact]
    public async Task HoldSeat_TrueParallelRequests_ExactlyOneSucceeds()
    {
        // A more literal "two simultaneous requests" simulation using Task.WhenAll
        // against two separate contexts. Regardless of exactly how the two tasks'
        // reads/writes interleave, the seat-row concurrency check guarantees only
        // one caller ever ends up holding the seat.
        var dbName = Guid.NewGuid().ToString();
        var (seatId, attendee1Id, attendee2Id) = SeedEventWithOneSeat(dbName);

        await using var ctx1 = NewContext(dbName);
        await using var ctx2 = NewContext(dbName);
        var service1 = NewBookingService(ctx1);
        var service2 = NewBookingService(ctx2);

        var task1 = SafeHold(service1, attendee1Id, seatId);
        var task2 = SafeHold(service2, attendee2Id, seatId);
        var results = await Task.WhenAll(task1, task2);

        var successCount = results.Count(r => r.succeeded);
        var conflictCount = results.Count(r => !r.succeeded);

        Assert.Equal(1, successCount);
        Assert.Equal(1, conflictCount);

        await using var verifyCtx = NewContext(dbName);
        var finalSeat = await verifyCtx.Seats.FirstAsync(s => s.Id == seatId);
        Assert.Equal(SeatStatus.Held, finalSeat.Status);
    }

    private static async Task<(bool succeeded, string? error)> SafeHold(BookingService service, Guid userId, Guid seatId)
    {
        try
        {
            await service.HoldSeatAsync(userId, seatId);
            return (true, null);
        }
        catch (ConflictException ex)
        {
            return (false, ex.Message);
        }
    }

    [Fact]
    public async Task ConfirmBooking_WhenHoldWindowExpired_ReleasesSeatAndThrowsConflict()
    {
        var dbName = Guid.NewGuid().ToString();
        var (seatId, attendee1Id, _) = SeedEventWithOneSeat(dbName);

        Guid bookingId;
        await using (var holdCtx = NewContext(dbName))
        {
            var holdService = NewBookingService(holdCtx);
            var booking = await holdService.HoldSeatAsync(attendee1Id, seatId);
            bookingId = booking.Id;
        }

        // Fast-forward: simulate the 5-minute hold window having already passed.
        await using (var expireCtx = NewContext(dbName))
        {
            var seat = await expireCtx.Seats.FirstAsync(s => s.Id == seatId);
            seat.HoldExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1);
            await expireCtx.SaveChangesAsync();
        }

        await using var confirmCtx = NewContext(dbName);
        var confirmService = NewBookingService(confirmCtx);

        var ex = await Assert.ThrowsAsync<ConflictException>(
            () => confirmService.ConfirmBookingAsync(attendee1Id, bookingId));
        Assert.Contains("expired", ex.Message, StringComparison.OrdinalIgnoreCase);

        await using var verifyCtx = NewContext(dbName);
        var finalSeat = await verifyCtx.Seats.FirstAsync(s => s.Id == seatId);
        Assert.Equal(SeatStatus.Available, finalSeat.Status);
        Assert.Null(finalSeat.HeldByUserId);
    }
}

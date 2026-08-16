using EventBookingPlatform.Api.Common.Auth;
using EventBookingPlatform.Api.Data;
using EventBookingPlatform.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EventBookingPlatform.Api.BackgroundServices;

// Runs continuously in the background and sweeps up seat holds whose 5-minute
// window has expired without a confirmation, releasing the seat back to
// Available. This is a safety net: HoldSeatAsync/ConfirmBookingAsync already do
// lazy expiry check-on-read, so a stale hold never blocks the *next* request
// regardless of whether this sweep has run yet — but without this service a
// seat nobody ever tries to touch again would stay "Held" forever.
public class HoldExpiryService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<HoldExpiryService> _logger;
    private readonly SeatHoldSettings _settings;

    public HoldExpiryService(
        IServiceScopeFactory scopeFactory,
        ILogger<HoldExpiryService> logger,
        IOptions<SeatHoldSettings> settings)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _settings = settings.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var interval = TimeSpan.FromSeconds(Math.Max(5, _settings.ExpirySweepIntervalSeconds));
        using var timer = new PeriodicTimer(interval);

        _logger.LogInformation(
            "HoldExpiryService started, sweeping every {Interval}s", interval.TotalSeconds);

        do
        {
            try
            {
                await ReleaseExpiredHoldsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                // Never let one bad sweep kill the background service.
                _logger.LogError(ex, "Error while releasing expired seat holds");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task ReleaseExpiredHoldsAsync(CancellationToken ct)
    {
        using var scope = _scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var now = DateTime.UtcNow;

        var expiredSeats = await db.Seats
            .Where(s => s.Status == SeatStatus.Held
                        && s.HoldExpiresAtUtc != null
                        && s.HoldExpiresAtUtc <= now)
            .ToListAsync(ct);

        if (expiredSeats.Count == 0)
            return;

        var seatIds = expiredSeats.Select(s => s.Id).ToList();

        var expiredBookings = await db.Bookings
            .Where(b => seatIds.Contains(b.SeatId) && b.Status == BookingStatus.Hold)
            .ToListAsync(ct);

        foreach (var seat in expiredSeats)
        {
            seat.Status = SeatStatus.Available;
            seat.HeldByUserId = null;
            seat.HoldExpiresAtUtc = null;
        }

        foreach (var booking in expiredBookings)
            booking.Status = BookingStatus.Expired;

        try
        {
            await db.SaveChangesAsync(ct);
            _logger.LogInformation("Released {Count} expired seat hold(s)", expiredSeats.Count);
        }
        catch (DbUpdateConcurrencyException)
        {
            // A seat we picked up got confirmed/re-held in the moment between our
            // read and our write. That's fine — it's no longer stale, so just
            // skip it this cycle rather than overwrite someone else's change.
            _logger.LogInformation(
                "Skipped one or more seats that changed concurrently during the expiry sweep");
        }
    }
}

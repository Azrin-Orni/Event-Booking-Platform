using EventBookingPlatform.Api.Common;
using EventBookingPlatform.Api.Common.Auth;
using EventBookingPlatform.Api.Data;
using EventBookingPlatform.Api.DTOs.Bookings;
using EventBookingPlatform.Api.Models;
using EventBookingPlatform.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace EventBookingPlatform.Api.Services;

public class BookingService : IBookingService
{
    private readonly AppDbContext _db;
    private readonly SeatHoldSettings _holdSettings;

    public BookingService(AppDbContext db, IOptions<SeatHoldSettings> holdSettings)
    {
        _db = db;
        _holdSettings = holdSettings.Value;
    }

    public async Task<BookingResponse> HoldSeatAsync(Guid userId, Guid seatId)
    {
        // Loaded WITH tracking (default) — EF remembers the RowVersion/xmin this
        // read returned, and will send it back as the concurrency check on SaveChanges.
        var seat = await _db.Seats
            .Include(s => s.Event)
            .FirstOrDefaultAsync(s => s.Id == seatId)
            ?? throw new NotFoundException("Seat not found.");

        // Lazy expiry: even if the background sweep hasn't run yet, a hold whose
        // time has passed is treated as free right here.
        var holdIsStale = seat.Status == SeatStatus.Held
            && seat.HoldExpiresAtUtc.HasValue
            && seat.HoldExpiresAtUtc.Value <= DateTime.UtcNow;

        if (seat.Status == SeatStatus.Booked)
            throw new ConflictException("This seat is already booked.");

        if (seat.Status == SeatStatus.Held && !holdIsStale)
            throw new ConflictException("This seat is currently held by another attendee.");

        seat.Status = SeatStatus.Held;
        seat.HeldByUserId = userId;
        seat.HoldExpiresAtUtc = DateTime.UtcNow.AddMinutes(_holdSettings.HoldDurationMinutes);

        var booking = new Booking
        {
            SeatId = seat.Id,
            UserId = userId,
            Status = BookingStatus.Hold
        };
        _db.Bookings.Add(booking);

        try
        {
            // EF issues: UPDATE "Seats" SET "Status" = ... WHERE "Id" = @seatId AND "xmin" = @originalXmin
            // If another request already updated this seat (its xmin moved on),
            // zero rows match and EF throws DbUpdateConcurrencyException — this
            // is the actual enforcement point for requirement #5.
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "This seat was just taken by another request. Please pick a different seat.");
        }

        return ToResponse(booking, seat);
    }

    public async Task<BookingResponse> ConfirmBookingAsync(Guid userId, Guid bookingId)
    {
        var booking = await _db.Bookings
            .Include(b => b.Seat)
            .ThenInclude(s => s!.Event)
            .FirstOrDefaultAsync(b => b.Id == bookingId)
            ?? throw new NotFoundException("Booking not found.");

        if (booking.UserId != userId)
            throw new ForbiddenException("You do not own this booking.");

        if (booking.Status != BookingStatus.Hold)
            throw new ValidationAppException($"Booking is not awaiting confirmation (status: {booking.Status}).");

        var seat = booking.Seat!;

        if (seat.HoldExpiresAtUtc is null || seat.HoldExpiresAtUtc.Value <= DateTime.UtcNow)
        {
            // The 5-minute window closed before the attendee confirmed. Release
            // the seat and surface this as a conflict rather than silently booking it.
            booking.Status = BookingStatus.Expired;
            seat.Status = SeatStatus.Available;
            seat.HeldByUserId = null;
            seat.HoldExpiresAtUtc = null;

            try
            {
                await _db.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                // Someone/something else already changed the seat — fine, our
                // job here (releasing it) is effectively already done.
            }

            throw new ConflictException("Your hold on this seat expired. Please try holding it again.");
        }

        seat.Status = SeatStatus.Booked;
        seat.HeldByUserId = null;
        seat.HoldExpiresAtUtc = null;

        booking.Status = BookingStatus.Confirmed;
        booking.ConfirmedAtUtc = DateTime.UtcNow;

        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException(
                "This seat changed state while you were confirming. Please refresh and try again.");
        }

        return ToResponse(booking, seat);
    }

    public async Task<List<BookingResponse>> GetMyBookingsAsync(Guid userId)
    {
        var bookings = await _db.Bookings
            .Include(b => b.Seat)
            .ThenInclude(s => s!.Event)
            .Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAtUtc)
            .ToListAsync();

        return bookings.Select(b => ToResponse(b, b.Seat!)).ToList();
    }

    private static BookingResponse ToResponse(Booking booking, Seat seat) => new()
    {
        Id = booking.Id,
        SeatId = seat.Id,
        SeatLabel = $"{seat.RowLabel}{seat.SeatNumber}",
        EventId = seat.EventId,
        EventName = seat.Event?.Name ?? string.Empty,
        Status = booking.Status,
        CreatedAtUtc = booking.CreatedAtUtc,
        HoldExpiresAtUtc = seat.HoldExpiresAtUtc,
        ConfirmedAtUtc = booking.ConfirmedAtUtc
    };
}

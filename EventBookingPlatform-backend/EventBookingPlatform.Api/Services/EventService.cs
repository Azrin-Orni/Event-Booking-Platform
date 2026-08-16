using EventBookingPlatform.Api.Common;
using EventBookingPlatform.Api.Data;
using EventBookingPlatform.Api.DTOs.Events;
using EventBookingPlatform.Api.DTOs.Seats;
using EventBookingPlatform.Api.Models;
using EventBookingPlatform.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace EventBookingPlatform.Api.Services;

public class EventService : IEventService
{
    private readonly AppDbContext _db;

    public EventService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<EventSummaryResponse> CreateEventAsync(Guid organizerId, CreateEventRequest request)
    {
        var newEvent = new Event
        {
            Name = request.Name.Trim(),
            Venue = request.Venue.Trim(),
            EventDateUtc = request.EventDateUtc,
            OrganizerId = organizerId
        };

        foreach (var row in request.SeatRows)
        {
            for (var seatNumber = 1; seatNumber <= row.SeatCount; seatNumber++)
            {
                newEvent.Seats.Add(new Seat
                {
                    EventId = newEvent.Id,
                    RowLabel = row.RowLabel.Trim().ToUpperInvariant(),
                    SeatNumber = seatNumber,
                    Status = SeatStatus.Available
                });
            }
        }

        _db.Events.Add(newEvent);
        await _db.SaveChangesAsync();

        return ToSummary(newEvent);
    }

    public async Task<List<EventSummaryResponse>> GetEventsAsync()
    {
        var events = await _db.Events
            .Include(e => e.Seats)
            .OrderByDescending(e => e.CreatedAtUtc)
            .ToListAsync();

        return events.Select(ToSummary).ToList();
    }

    public async Task<EventDetailResponse> GetEventDetailAsync(Guid eventId)
    {
        var ev = await _db.Events
            .Include(e => e.Seats)
            .FirstOrDefaultAsync(e => e.Id == eventId)
            ?? throw new NotFoundException("Event not found.");

        var summary = ToSummary(ev);

        return new EventDetailResponse
        {
            Id = summary.Id,
            Name = summary.Name,
            Venue = summary.Venue,
            EventDateUtc = summary.EventDateUtc,
            TotalSeats = summary.TotalSeats,
            AvailableSeats = summary.AvailableSeats,
            Seats = ev.Seats
                .OrderBy(s => s.RowLabel).ThenBy(s => s.SeatNumber)
                .Select(s => new SeatResponse
                {
                    Id = s.Id,
                    RowLabel = s.RowLabel,
                    SeatNumber = s.SeatNumber,
                    Status = s.Status,
                    HoldExpiresAtUtc = s.HoldExpiresAtUtc
                }).ToList()
        };
    }

    private static EventSummaryResponse ToSummary(Event ev) => new()
    {
        Id = ev.Id,
        Name = ev.Name,
        Venue = ev.Venue,
        EventDateUtc = ev.EventDateUtc,
        TotalSeats = ev.Seats.Count,
        AvailableSeats = ev.Seats.Count(s => s.Status == SeatStatus.Available)
    };
}

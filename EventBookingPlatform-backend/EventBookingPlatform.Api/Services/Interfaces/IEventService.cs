using EventBookingPlatform.Api.DTOs.Events;

namespace EventBookingPlatform.Api.Services.Interfaces;

public interface IEventService
{
    Task<EventSummaryResponse> CreateEventAsync(Guid organizerId, CreateEventRequest request);
    Task<List<EventSummaryResponse>> GetEventsAsync();
    Task<EventDetailResponse> GetEventDetailAsync(Guid eventId);
}

using EventBookingPlatform.Api.DTOs.Bookings;

namespace EventBookingPlatform.Api.Services.Interfaces;

public interface IBookingService
{
    Task<BookingResponse> HoldSeatAsync(Guid userId, Guid seatId);
    Task<BookingResponse> ConfirmBookingAsync(Guid userId, Guid bookingId);
    Task<List<BookingResponse>> GetMyBookingsAsync(Guid userId);
}

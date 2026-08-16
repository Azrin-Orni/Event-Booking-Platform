namespace EventBookingPlatform.Api.Models;

public enum UserRole
{
    Organizer,
    Attendee
}

public enum SeatStatus
{
    Available,
    Held,
    Booked
}

public enum BookingStatus
{
    Hold,
    Confirmed,
    Expired,
    Cancelled
}

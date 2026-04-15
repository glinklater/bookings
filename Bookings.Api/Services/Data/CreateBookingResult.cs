using Bookings.Contracts;

namespace Bookings.Services;

public abstract record CreateBookingResult
{
    public record Success(BookingDto Booking) : CreateBookingResult;
    public record DepartureNotFound : CreateBookingResult;
    public record InvalidRequest(string Field, string Reason) : CreateBookingResult;
    public record InsufficientCapacity(int Available, int Requested) : CreateBookingResult;
}

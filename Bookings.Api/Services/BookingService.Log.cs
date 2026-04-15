namespace Bookings.Services;

public partial class BookingService
{
    [LoggerMessage(Level = LogLevel.Information, Message = "Booking created: {BookingId} on departure {DepartureId} for {PassengerCount} passengers")]
    private partial void LogBookingCreated(Guid bookingId, ulong departureId, int passengerCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Booking creation rejected: invalid passenger count {PassengerCount} for departure {DepartureId}")]
    private partial void LogInvalidPassengerCount(ulong departureId, int passengerCount);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Booking creation rejected: departure {DepartureId} not found")]
    private partial void LogDepartureNotFound(ulong departureId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Booking creation rejected: insufficient capacity for {PassengerCount} passengers on departure {DepartureId}")]
    private partial void LogInsufficientCapacity(ulong departureId, int passengerCount);

    [LoggerMessage(Level = LogLevel.Information, Message = "Booking cancelled: {BookingId} on departure {DepartureId}")]
    private partial void LogBookingCancelled(Guid bookingId, ulong departureId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Booking cancellation failed: booking {BookingId} not found on departure {DepartureId}")]
    private partial void LogBookingNotFound(Guid bookingId, ulong departureId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Booking creation rejected: invalid passenger name for departure {DepartureId}")]
    private partial void LogInvalidPassengerName(ulong departureId);

    [LoggerMessage(Level = LogLevel.Information, Message = "Manifest retrieved for departure {DepartureId}: {PassengerOccupancy} total passengers")]
    private partial void LogManifestRetrieved(ulong departureId, int passengerOccupancy);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Manifest request failed: departure {DepartureId} not found")]
    private partial void LogManifestDepartureNotFound(ulong departureId);
}

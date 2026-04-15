namespace Bookings;

public class Booking
{
    public Guid Id { get; set; }
    public ulong DepartureId { get; set; }
    public required string PassengerName { get; set; }
    public int PassengerCount { get; set; }
    public DateTime CreatedAt { get; set; }

    public Departure Departure { get; set; } = null!;
}

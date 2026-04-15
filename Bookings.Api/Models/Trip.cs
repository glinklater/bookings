namespace Bookings;

public class Trip
{
    public ulong Id { get; set; }
    public uint RouteId { get; set; }
    public DateTime DepartureTime { get; set; }

    public Route Route { get; set; } = null!;
    public ICollection<Departure> Departures { get; set; } = [];
}

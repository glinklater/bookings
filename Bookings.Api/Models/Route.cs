namespace Bookings;

public class Route
{
    public uint Id { get; set; }
    public required string Name { get; set; }

    public ICollection<RoutePort> RoutePorts { get; set; } = [];
    public ICollection<Trip> Trips { get; set; } = [];
}

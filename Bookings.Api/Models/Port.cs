namespace Bookings;

public class Port
{
    public uint Id { get; set; }
    public required string Name { get; set; }

    public ICollection<RoutePort> RoutePorts { get; set; } = [];
}

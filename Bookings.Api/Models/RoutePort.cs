namespace Bookings;

public class RoutePort
{
    public uint RouteId { get; set; }
    public uint PortId { get; set; }
    public int SequenceOrder { get; set; }
    public int AllocatedTripTimeMinutes { get; set; }

    public Route Route { get; set; } = null!;
    public Port Port { get; set; } = null!;
}

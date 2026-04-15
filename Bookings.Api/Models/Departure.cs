namespace Bookings;

public class Departure
{
    public ulong Id { get; set; }
    public ulong TripId { get; set; }
    public uint OriginPortId { get; set; }
    public uint DestinationPortId { get; set; }
    public int SequenceOrder { get; set; }
    public int Capacity { get; set; }
    public DateTime DepartureTime { get; set; }
    public DateTime ArrivalTime { get; set; }

    public Trip Trip { get; set; } = null!;
    public Port OriginPort { get; set; } = null!;
    public Port DestinationPort { get; set; } = null!;
    public ICollection<Booking> Bookings { get; set; } = [];
}

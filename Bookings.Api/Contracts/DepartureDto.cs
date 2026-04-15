using System.ComponentModel.DataAnnotations;
using Bookings.OpenApi;

namespace Bookings.Contracts;

[Display(Name = "Departure", Description = "Describes a single-leg departure between two ports")]
public record DepartureDto(
    [property: Example(1234567890)]
    ulong Id,

    [property: Example("Bergen → Kristiansand")]
    string RouteName,

    PortDto From,
    PortDto To,
    DateTime DepartureTime,
    DateTime ArrivalTime,

    [property: Example(500)]
    int PassengerCapacity,

    [property: Example(458)]
    int PassengerAvailability);

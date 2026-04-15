using System.ComponentModel.DataAnnotations;
using Bookings.OpenApi;

namespace Bookings.Contracts;

[Display(Name = "Manifest", Description = "Describes the manifest for a departure")]
public record ManifestDto(
    [property: Example(1234567890)]
    ulong DepartureId,

    [property: Example("Bergen → Kristiansand")]
    string RouteName,

    [property: Display(Description = "Origin port")]
    PortDto From,

    [property: Display(Description = "Destination port")]
    PortDto To,

    [property: Example(500)]
    [property: Display(Description = "Total passenger capacity")]
    int PassengerCapacity,

    [property: Example(42)]
    [property: Display(Description = "Total passenger count")]
    int PassengerOccupancy,

    [property: Display(Description = "List of bookings on this departure")]
    List<BookingDto> Bookings);

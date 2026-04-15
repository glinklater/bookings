using System.ComponentModel.DataAnnotations;
using Bookings.OpenApi;

namespace Bookings.Contracts;

[Display(Name = "Booking")]
public record BookingDto(
    Guid Id,

    [property: Example("Ola Normann")]
    string Name,

    [property: Example(3)]
    int PassengerCount);

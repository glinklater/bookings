using System.ComponentModel.DataAnnotations;
using Bookings.OpenApi;

namespace Bookings.Contracts;

[Display(Name = "Booking Request")]
public record BookingCreateRequest(
    [property: Example("Ola Normann")]
    string Name,

    [property: Example(3)]
    int PassengerCount);

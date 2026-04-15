using System.ComponentModel.DataAnnotations;
using Bookings.OpenApi;
using Microsoft.AspNetCore.Mvc;

namespace Bookings.Contracts;

[Display(Name = "Capacity", Description = "Indicates insufficient capacity")]
public record CapacityProblemDetailsExtension(
    [property: Example(3)]
    int Available,

    [property: Example(4)]
    int Requested);

public class InsufficientCapacityProblemDetails : ProblemDetails
{
    public CapacityProblemDetailsExtension? PassengerCapacity { get; set; }
}

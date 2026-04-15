using System.ComponentModel.DataAnnotations;
using Bookings.OpenApi;

namespace Bookings.Contracts;

[Display(Name = "Port", Description = "Identifies a port. Name is for display purposes only.")]
public record PortDto(
    [property: Example(1)]
    uint Id,

    [property: Example("Bergen")]
    string? Name = null);

using System.ComponentModel.DataAnnotations;
using Bookings.OpenApi;

namespace Bookings.Contracts;

[Display(Name = "Response Envelope")]
public record PagedResponse<T>(
    List<T> Items,
    
    [property: Example(42)]
    int TotalCount,

    [property: Example(50)]
    int Limit,

    [property: Example(0)]
    int Skip);

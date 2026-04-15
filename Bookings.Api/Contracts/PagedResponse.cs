namespace Bookings.Contracts;

public record PagedResponse<T>(
    List<T> Items,
    int TotalCount,
    int Limit,
    int Skip);

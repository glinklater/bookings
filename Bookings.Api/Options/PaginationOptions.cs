namespace Bookings.Options;

public class PaginationOptions
{
    public int DefaultLimit { get; set; } = 50;
    public int MaxLimit { get; set; } = 200;
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Bookings;

public sealed class DataContextDesignTimeFactory : IDesignTimeDbContextFactory<BookingsDbContext>
{
    public BookingsDbContext CreateDbContext(string[] args)
    {
        return new BookingsDbContext(
            BookingsDbContext.DefaultOptions(
                new DbContextOptionsBuilder<BookingsDbContext>()).Options);
    }
}

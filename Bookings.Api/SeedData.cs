using Microsoft.EntityFrameworkCore;

namespace Bookings;

public static class SeedData
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingsDbContext>();

        if (await db.Trips.AnyAsync())
            return;

        // Ports
        var bergen = new Port { Id = 1, Name = "Bergen" };
        var stavanger = new Port { Id = 2, Name = "Stavanger" };
        var hirtshals = new Port { Id = 3, Name = "Hirtshals" };
        var kristiansand = new Port { Id = 4, Name = "Kristiansand" };

        db.Ports.AddRange(bergen, stavanger, hirtshals, kristiansand);

        // Routes
        var outboundRoute = new Route { Id = 1, Name = "Bergen → Kristiansand" };
        var returnRoute = new Route { Id = 2, Name = "Kristiansand → Bergen" };

        db.Routes.AddRange(outboundRoute, returnRoute);

        // RoutePort ordering
        db.RoutePorts.AddRange(
            new RoutePort { RouteId = 1, PortId = 1, SequenceOrder = 0, AllocatedTripTimeMinutes = 240 },
            new RoutePort { RouteId = 1, PortId = 2, SequenceOrder = 1, AllocatedTripTimeMinutes = 480 },
            new RoutePort { RouteId = 1, PortId = 3, SequenceOrder = 2, AllocatedTripTimeMinutes = 180 },
            new RoutePort { RouteId = 1, PortId = 4, SequenceOrder = 3, AllocatedTripTimeMinutes = 0 },

            new RoutePort { RouteId = 2, PortId = 4, SequenceOrder = 0, AllocatedTripTimeMinutes = 180 },
            new RoutePort { RouteId = 2, PortId = 3, SequenceOrder = 1, AllocatedTripTimeMinutes = 480 },
            new RoutePort { RouteId = 2, PortId = 2, SequenceOrder = 2, AllocatedTripTimeMinutes = 240 },
            new RoutePort { RouteId = 2, PortId = 1, SequenceOrder = 3, AllocatedTripTimeMinutes = 0 }
        );

        // Trips (schedule-level grouping) — future-dated
        var tomorrow = DateTime.UtcNow.Date.AddDays(1).AddHours(9);
        var dayAfter = DateTime.UtcNow.Date.AddDays(2).AddHours(9);

        var outboundTrip = new Trip { Id = 1, RouteId = 1, DepartureTime = tomorrow };
        var returnTrip = new Trip { Id = 2, RouteId = 2, DepartureTime = dayAfter };

        db.Trips.AddRange(outboundTrip, returnTrip);

        // Departures (single-leg: Bergen→Stavanger, Stavanger→Hirtshals, Hirtshals→Kristiansand)
        db.Departures.AddRange(
            new Departure
            {
                Id = 1, TripId = 1, SequenceOrder = 0,
                OriginPortId = 1, DestinationPortId = 2,
                Capacity = 500,
                DepartureTime = tomorrow,
                ArrivalTime = tomorrow.AddHours(4)
            },
            new Departure
            {
                Id = 2, TripId = 1, SequenceOrder = 1,
                OriginPortId = 2, DestinationPortId = 3,
                Capacity = 500,
                DepartureTime = tomorrow.AddHours(4).AddMinutes(30),
                ArrivalTime = tomorrow.AddHours(12).AddMinutes(30)
            },
            new Departure
            {
                Id = 3, TripId = 1, SequenceOrder = 2,
                OriginPortId = 3, DestinationPortId = 4,
                Capacity = 500,
                DepartureTime = tomorrow.AddHours(13),
                ArrivalTime = tomorrow.AddHours(16)
            },
            // Return: Kristiansand→Hirtshals→Stavanger→Bergen
            new Departure
            {
                Id = 4, TripId = 2, SequenceOrder = 0,
                OriginPortId = 4, DestinationPortId = 3,
                Capacity = 500,
                DepartureTime = dayAfter,
                ArrivalTime = dayAfter.AddHours(3)
            },
            new Departure
            {
                Id = 5, TripId = 2, SequenceOrder = 1,
                OriginPortId = 3, DestinationPortId = 2,
                Capacity = 500,
                DepartureTime = dayAfter.AddHours(3).AddMinutes(30),
                ArrivalTime = dayAfter.AddHours(11).AddMinutes(30)
            },
            new Departure
            {
                Id = 6, TripId = 2, SequenceOrder = 2,
                OriginPortId = 2, DestinationPortId = 1,
                Capacity = 500,
                DepartureTime = dayAfter.AddHours(12),
                ArrivalTime = dayAfter.AddHours(16)
            }
        );

        await db.SaveChangesAsync();
    }
}

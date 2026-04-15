using Bookings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Bookings.Tests.Unit.Helpers;

public static class TestData
{
    private static int _idCounter;

    /// <summary>
    /// Creates a BookingsDbContext backed by SQLite in-memory.
    /// Caller must dispose both the context and the connection.
    /// The connection must stay open for the lifetime of the test.
    /// </summary>
    public static (BookingsDbContext Db, SqliteConnection Connection) CreateDbContext()
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<BookingsDbContext>()
            .UseSqlite(connection)
            .Options;

        var db = new TestBookingsDbContext(options);
        db.Database.EnsureCreated();

        return (db, connection);
    }

    public static Port CreatePort(string name = "Test Port")
    {
        return new Port
        {
            Id = (uint)Interlocked.Increment(ref _idCounter),
            Name = name
        };
    }

    public static Route CreateRoute(string name, params Port[] ports)
    {
        var route = new Route
        {
            Id = (uint)Interlocked.Increment(ref _idCounter),
            Name = name
        };

        for (int i = 0; i < ports.Length; i++)
        {
            route.RoutePorts.Add(new RoutePort
            {
                RouteId = route.Id,
                PortId = ports[i].Id,
                Route = route,
                Port = ports[i],
                SequenceOrder = i + 1,
                AllocatedTripTimeMinutes = 60
            });
        }

        return route;
    }

    public static Trip CreateTrip(Route route, DateTime? departureTime = null)
    {
        return new Trip
        {
            Id = (ulong)Interlocked.Increment(ref _idCounter),
            RouteId = route.Id,
            Route = route,
            DepartureTime = departureTime ?? DateTime.UtcNow.AddDays(1)
        };
    }

    public static Departure CreateDeparture(
        Trip trip,
        Port origin,
        Port destination,
        int capacity = 100,
        DateTime? departureTime = null,
        DateTime? arrivalTime = null,
        int sequenceOrder = 1)
    {
        var depTime = departureTime ?? DateTime.UtcNow.AddDays(1);
        return new Departure
        {
            Id = (ulong)Interlocked.Increment(ref _idCounter),
            TripId = trip.Id,
            Trip = trip,
            OriginPortId = origin.Id,
            OriginPort = origin,
            DestinationPortId = destination.Id,
            DestinationPort = destination,
            Capacity = capacity,
            DepartureTime = depTime,
            ArrivalTime = arrivalTime ?? depTime.AddHours(4),
            SequenceOrder = sequenceOrder
        };
    }

    public static Booking CreateBooking(
        Departure departure,
        string name = "Test Passenger",
        int passengerCount = 1)
    {
        return new Booking
        {
            Id = Guid.CreateVersion7(),
            DepartureId = departure.Id,
            Departure = departure,
            PassengerName = name,
            PassengerCount = passengerCount,
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <summary>
    /// Builds a complete entity graph (ports, route, trip, departure, bookings),
    /// saves it to the database, and returns the departure.
    /// </summary>
    public static async Task<Departure> SeedDepartureWithBookings(
        BookingsDbContext db,
        int capacity = 100,
        params (string Name, int Count)[] bookings)
    {
        var origin = CreatePort("Origin");
        var destination = CreatePort("Destination");
        var route = CreateRoute("Test Route", origin, destination);
        var trip = CreateTrip(route);
        var departure = CreateDeparture(trip, origin, destination, capacity);

        db.Ports.AddRange(origin, destination);
        db.Routes.Add(route);
        db.Trips.Add(trip);
        db.Departures.Add(departure);

        foreach (var (name, count) in bookings)
        {
            var booking = CreateBooking(departure, name, count);
            departure.Bookings.Add(booking);
            db.Bookings.Add(booking);
        }

        await db.SaveChangesAsync();
        return departure;
    }
}

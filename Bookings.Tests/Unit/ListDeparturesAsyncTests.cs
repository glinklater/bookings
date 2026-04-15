using Bookings;
using Bookings.Options;
using Bookings.Services;
using Bookings.Tests.Unit.Helpers;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Bookings.Tests.Unit;

[TestFixture]
public class ListDeparturesAsyncTests
{
    private BookingsDbContext _db = null!;
    private SqliteConnection _connection = null!;
    private BookingService _sut = null!;
    private BookingsTelemetry _telemetry = null!;

    [SetUp]
    public void SetUp()
    {
        (_db, _connection) = TestData.CreateDbContext();
        _telemetry = new BookingsTelemetry(Substitute.For<IServiceProvider>());

        var optionsSnapshot = Substitute.For<IOptionsSnapshot<PaginationOptions>>();
        optionsSnapshot.Get("ListDepartures").Returns(new PaginationOptions
        {
            DefaultLimit = 50,
            MaxLimit = 200
        });

        _sut = new BookingService(_db, _telemetry, Substitute.For<ILogger<BookingService>>(), optionsSnapshot);
    }

    [TearDown]
    public void TearDown()
    {
        _telemetry.Dispose();
        _db.Dispose();
        _connection.Dispose();
    }

    [Test]
    public async Task ListDeparturesAsync_NoDepartures_ReturnsEmptyList()
    {
        var result = await _sut.ListDeparturesAsync();

        Assert.That(result.Items, Is.Empty);
        Assert.That(result.TotalCount, Is.EqualTo(0));
    }

    [Test]
    public async Task ListDeparturesAsync_MultipleDepartures_ReturnsOrderedByDepartureTimeDesc()
    {
        var origin = TestData.CreatePort("Bergen");
        var destination = TestData.CreatePort("Stavanger");
        var route = TestData.CreateRoute("Bergen → Stavanger", origin, destination);
        var trip = TestData.CreateTrip(route);

        var later = TestData.CreateDeparture(trip, origin, destination, 100,
            departureTime: DateTime.UtcNow.AddDays(2));
        var earlier = TestData.CreateDeparture(trip, origin, destination, 100,
            departureTime: DateTime.UtcNow.AddDays(1), sequenceOrder: 2);

        _db.Ports.AddRange(origin, destination);
        _db.Routes.Add(route);
        _db.Trips.Add(trip);
        _db.Departures.AddRange(later, earlier);
        await _db.SaveChangesAsync();

        var result = await _sut.ListDeparturesAsync();

        Assert.That(result.Items, Has.Count.EqualTo(2));
        Assert.That(result.TotalCount, Is.EqualTo(2));
        Assert.That(result.Items[0].DepartureTime, Is.GreaterThan(result.Items[1].DepartureTime));
    }

    [Test]
    public async Task ListDeparturesAsync_WithBookings_CalculatesPassengerAvailability()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 100,
            ("Alice", 30), ("Bob", 20));

        var result = await _sut.ListDeparturesAsync();

        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.Items[0].PassengerCapacity, Is.EqualTo(100));
        Assert.That(result.Items[0].PassengerAvailability, Is.EqualTo(50));
    }

    [Test]
    public async Task ListDeparturesAsync_MapsDtoFieldsCorrectly()
    {
        var origin = TestData.CreatePort("Bergen");
        var destination = TestData.CreatePort("Stavanger");
        var route = TestData.CreateRoute("Bergen → Stavanger", origin, destination);
        var trip = TestData.CreateTrip(route);
        var depTime = new DateTime(2026, 6, 1, 8, 0, 0, DateTimeKind.Utc);
        var arrTime = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        var departure = TestData.CreateDeparture(trip, origin, destination, 200,
            departureTime: depTime, arrivalTime: arrTime);

        _db.Ports.AddRange(origin, destination);
        _db.Routes.Add(route);
        _db.Trips.Add(trip);
        _db.Departures.Add(departure);
        await _db.SaveChangesAsync();

        var result = await _sut.ListDeparturesAsync();

        Assert.That(result.Items, Has.Count.EqualTo(1));
        var dto = result.Items[0];
        Assert.That(dto.Id, Is.EqualTo(departure.Id));
        Assert.That(dto.RouteName, Is.EqualTo("Bergen → Stavanger"));
        Assert.That(dto.From.Id, Is.EqualTo(origin.Id));
        Assert.That(dto.From.Name, Is.EqualTo("Bergen"));
        Assert.That(dto.To.Id, Is.EqualTo(destination.Id));
        Assert.That(dto.To.Name, Is.EqualTo("Stavanger"));
        Assert.That(dto.DepartureTime, Is.EqualTo(depTime));
        Assert.That(dto.ArrivalTime, Is.EqualTo(arrTime));
        Assert.That(dto.PassengerCapacity, Is.EqualTo(200));
    }

    [Test]
    public async Task ListDeparturesAsync_NoBookings_ShowsFullCapacityAsAvailable()
    {
        await TestData.SeedDepartureWithBookings(_db, capacity: 150);

        var result = await _sut.ListDeparturesAsync();

        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.Items[0].PassengerCapacity, Is.EqualTo(150));
        Assert.That(result.Items[0].PassengerAvailability, Is.EqualTo(150));
    }

    [Test]
    public async Task ListDeparturesAsync_SearchByOriginPort_ReturnsMatches()
    {
        var bergen = TestData.CreatePort("Bergen");
        var stavanger = TestData.CreatePort("Stavanger");
        var oslo = TestData.CreatePort("Oslo");
        var route1 = TestData.CreateRoute("Bergen → Stavanger", bergen, stavanger);
        var route2 = TestData.CreateRoute("Oslo → Stavanger", oslo, stavanger);
        var trip1 = TestData.CreateTrip(route1);
        var trip2 = TestData.CreateTrip(route2);
        var dep1 = TestData.CreateDeparture(trip1, bergen, stavanger, 100);
        var dep2 = TestData.CreateDeparture(trip2, oslo, stavanger, 100, sequenceOrder: 2);

        _db.Ports.AddRange(bergen, stavanger, oslo);
        _db.Routes.AddRange(route1, route2);
        _db.Trips.AddRange(trip1, trip2);
        _db.Departures.AddRange(dep1, dep2);
        await _db.SaveChangesAsync();

        var result = await _sut.ListDeparturesAsync(search: "Bergen");

        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.Items[0].From.Name, Is.EqualTo("Bergen"));
        Assert.That(result.TotalCount, Is.EqualTo(1));
    }

    [Test]
    public async Task ListDeparturesAsync_SearchByDestinationPort_ReturnsMatches()
    {
        var bergen = TestData.CreatePort("Bergen");
        var stavanger = TestData.CreatePort("Stavanger");
        var oslo = TestData.CreatePort("Oslo");
        var route1 = TestData.CreateRoute("Bergen → Stavanger", bergen, stavanger);
        var route2 = TestData.CreateRoute("Bergen → Oslo", bergen, oslo);
        var trip1 = TestData.CreateTrip(route1);
        var trip2 = TestData.CreateTrip(route2);
        var dep1 = TestData.CreateDeparture(trip1, bergen, stavanger, 100);
        var dep2 = TestData.CreateDeparture(trip2, bergen, oslo, 100, sequenceOrder: 2);

        _db.Ports.AddRange(bergen, stavanger, oslo);
        _db.Routes.AddRange(route1, route2);
        _db.Trips.AddRange(trip1, trip2);
        _db.Departures.AddRange(dep1, dep2);
        await _db.SaveChangesAsync();

        var result = await _sut.ListDeparturesAsync(search: "Oslo");

        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.Items[0].To.Name, Is.EqualTo("Oslo"));
        Assert.That(result.TotalCount, Is.EqualTo(1));
    }

    [Test]
    public async Task ListDeparturesAsync_SearchIsCaseInsensitive()
    {
        var bergen = TestData.CreatePort("Bergen");
        var stavanger = TestData.CreatePort("Stavanger");
        var route = TestData.CreateRoute("Bergen → Stavanger", bergen, stavanger);
        var trip = TestData.CreateTrip(route);
        var dep = TestData.CreateDeparture(trip, bergen, stavanger, 100);

        _db.Ports.AddRange(bergen, stavanger);
        _db.Routes.Add(route);
        _db.Trips.Add(trip);
        _db.Departures.Add(dep);
        await _db.SaveChangesAsync();

        var result = await _sut.ListDeparturesAsync(search: "bergen");

        Assert.That(result.Items, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task ListDeparturesAsync_SearchSubstring_ReturnsMatches()
    {
        var bergen = TestData.CreatePort("Bergen");
        var stavanger = TestData.CreatePort("Stavanger");
        var route = TestData.CreateRoute("Bergen → Stavanger", bergen, stavanger);
        var trip = TestData.CreateTrip(route);
        var dep = TestData.CreateDeparture(trip, bergen, stavanger, 100);

        _db.Ports.AddRange(bergen, stavanger);
        _db.Routes.Add(route);
        _db.Trips.Add(trip);
        _db.Departures.Add(dep);
        await _db.SaveChangesAsync();

        var result = await _sut.ListDeparturesAsync(search: "berg");

        Assert.That(result.Items, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task ListDeparturesAsync_SearchNoMatches_ReturnsEmptyWithZeroCount()
    {
        var bergen = TestData.CreatePort("Bergen");
        var stavanger = TestData.CreatePort("Stavanger");
        var route = TestData.CreateRoute("Bergen → Stavanger", bergen, stavanger);
        var trip = TestData.CreateTrip(route);
        var dep = TestData.CreateDeparture(trip, bergen, stavanger, 100);

        _db.Ports.AddRange(bergen, stavanger);
        _db.Routes.Add(route);
        _db.Trips.Add(trip);
        _db.Departures.Add(dep);
        await _db.SaveChangesAsync();

        var result = await _sut.ListDeparturesAsync(search: "Oslo");

        Assert.That(result.Items, Is.Empty);
        Assert.That(result.TotalCount, Is.EqualTo(0));
    }

    [Test]
    public async Task ListDeparturesAsync_LimitDefaultsToConfigured()
    {
        var bergen = TestData.CreatePort("Bergen");
        var stavanger = TestData.CreatePort("Stavanger");
        var route = TestData.CreateRoute("Bergen → Stavanger", bergen, stavanger);
        var trip = TestData.CreateTrip(route);

        _db.Ports.AddRange(bergen, stavanger);
        _db.Routes.Add(route);
        _db.Trips.Add(trip);

        for (int i = 0; i < 3; i++)
        {
            _db.Departures.Add(TestData.CreateDeparture(trip, bergen, stavanger, 100,
                departureTime: DateTime.UtcNow.AddDays(i), sequenceOrder: i + 1));
        }
        await _db.SaveChangesAsync();

        var result = await _sut.ListDeparturesAsync();

        Assert.That(result.Items, Has.Count.EqualTo(3));
        Assert.That(result.TotalCount, Is.EqualTo(3));
        Assert.That(result.Limit, Is.EqualTo(50));
        Assert.That(result.Skip, Is.EqualTo(0));
    }

    [Test]
    public async Task ListDeparturesAsync_LimitClampsToMaxLimit()
    {
        var bergen = TestData.CreatePort("Bergen");
        var stavanger = TestData.CreatePort("Stavanger");
        var route = TestData.CreateRoute("Bergen → Stavanger", bergen, stavanger);
        var trip = TestData.CreateTrip(route);
        var dep = TestData.CreateDeparture(trip, bergen, stavanger, 100);

        _db.Ports.AddRange(bergen, stavanger);
        _db.Routes.Add(route);
        _db.Trips.Add(trip);
        _db.Departures.Add(dep);
        await _db.SaveChangesAsync();

        var result = await _sut.ListDeparturesAsync(limit: 999);

        Assert.That(result.Limit, Is.EqualTo(200));
    }

    [Test]
    public async Task ListDeparturesAsync_ZeroOrNegativeLimit_ClampsToOne()
    {
        var bergen = TestData.CreatePort("Bergen");
        var stavanger = TestData.CreatePort("Stavanger");
        var route = TestData.CreateRoute("Bergen → Stavanger", bergen, stavanger);
        var trip = TestData.CreateTrip(route);

        _db.Ports.AddRange(bergen, stavanger);
        _db.Routes.Add(route);
        _db.Trips.Add(trip);

        for (int i = 0; i < 3; i++)
        {
            _db.Departures.Add(TestData.CreateDeparture(trip, bergen, stavanger, 100,
                departureTime: DateTime.UtcNow.AddDays(i), sequenceOrder: i + 1));
        }
        await _db.SaveChangesAsync();

        var result = await _sut.ListDeparturesAsync(limit: -5);

        Assert.That(result.Limit, Is.EqualTo(1));
        Assert.That(result.Items, Has.Count.EqualTo(1));
        Assert.That(result.TotalCount, Is.EqualTo(3));
    }

    [Test]
    public async Task ListDeparturesAsync_NegativeSkip_TreatedAsZero()
    {
        var bergen = TestData.CreatePort("Bergen");
        var stavanger = TestData.CreatePort("Stavanger");
        var route = TestData.CreateRoute("Bergen → Stavanger", bergen, stavanger);
        var trip = TestData.CreateTrip(route);
        var dep = TestData.CreateDeparture(trip, bergen, stavanger, 100);

        _db.Ports.AddRange(bergen, stavanger);
        _db.Routes.Add(route);
        _db.Trips.Add(trip);
        _db.Departures.Add(dep);
        await _db.SaveChangesAsync();

        var result = await _sut.ListDeparturesAsync(skip: -10);

        Assert.That(result.Skip, Is.EqualTo(0));
        Assert.That(result.Items, Has.Count.EqualTo(1));
    }

    [Test]
    public async Task ListDeparturesAsync_SkipAndLimit_ReturnsCorrectPage()
    {
        var bergen = TestData.CreatePort("Bergen");
        var stavanger = TestData.CreatePort("Stavanger");
        var route = TestData.CreateRoute("Bergen → Stavanger", bergen, stavanger);
        var trip = TestData.CreateTrip(route);

        _db.Ports.AddRange(bergen, stavanger);
        _db.Routes.Add(route);
        _db.Trips.Add(trip);

        for (int i = 0; i < 5; i++)
        {
            _db.Departures.Add(TestData.CreateDeparture(trip, bergen, stavanger, 100,
                departureTime: DateTime.UtcNow.AddDays(i + 1), sequenceOrder: i + 1));
        }
        await _db.SaveChangesAsync();

        var result = await _sut.ListDeparturesAsync(limit: 2, skip: 2);

        Assert.That(result.Items, Has.Count.EqualTo(2));
        Assert.That(result.TotalCount, Is.EqualTo(5));
        Assert.That(result.Limit, Is.EqualTo(2));
        Assert.That(result.Skip, Is.EqualTo(2));
    }

    [Test]
    public async Task ListDeparturesAsync_TotalCountReflectsFilteredCount()
    {
        var bergen = TestData.CreatePort("Bergen");
        var stavanger = TestData.CreatePort("Stavanger");
        var oslo = TestData.CreatePort("Oslo");
        var route1 = TestData.CreateRoute("Bergen → Stavanger", bergen, stavanger);
        var route2 = TestData.CreateRoute("Oslo → Stavanger", oslo, stavanger);
        var trip1 = TestData.CreateTrip(route1);
        var trip2 = TestData.CreateTrip(route2);

        _db.Ports.AddRange(bergen, stavanger, oslo);
        _db.Routes.AddRange(route1, route2);
        _db.Trips.AddRange(trip1, trip2);

        for (int i = 0; i < 3; i++)
        {
            _db.Departures.Add(TestData.CreateDeparture(trip1, bergen, stavanger, 100,
                departureTime: DateTime.UtcNow.AddDays(i + 1), sequenceOrder: i + 1));
        }
        _db.Departures.Add(TestData.CreateDeparture(trip2, oslo, stavanger, 100,
            departureTime: DateTime.UtcNow.AddDays(5), sequenceOrder: 4));
        await _db.SaveChangesAsync();

        var result = await _sut.ListDeparturesAsync(search: "Bergen", limit: 2);

        Assert.That(result.Items, Has.Count.EqualTo(2));
        Assert.That(result.TotalCount, Is.EqualTo(3));
    }
}

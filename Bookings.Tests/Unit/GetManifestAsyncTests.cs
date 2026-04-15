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
public class GetManifestAsyncTests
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
        optionsSnapshot.Get("ListDepartures").Returns(new PaginationOptions { DefaultLimit = 50, MaxLimit = 200 });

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
    public async Task GetManifestAsync_WithBookings_ReturnsCorrectOccupancyAndBookingList()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 100,
            ("Alice", 3), ("Bob", 5));

        var result = await _sut.GetManifestAsync(departure.Id);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.PassengerOccupancy, Is.EqualTo(8));
        Assert.That(result.Bookings, Has.Count.EqualTo(2));
    }

    [Test]
    public async Task GetManifestAsync_NoBookings_ReturnsZeroOccupancyAndEmptyList()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 100);

        var result = await _sut.GetManifestAsync(departure.Id);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.PassengerOccupancy, Is.EqualTo(0));
        Assert.That(result.Bookings, Is.Empty);
    }

    [Test]
    public async Task GetManifestAsync_NonExistentDeparture_ReturnsNull()
    {
        var result = await _sut.GetManifestAsync(99999);

        Assert.That(result, Is.Null);
    }

    [Test]
    public async Task GetManifestAsync_MultipleBookings_SumsPassengerCountsCorrectly()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 500,
            ("Alice", 10), ("Bob", 25), ("Carol", 15));

        var result = await _sut.GetManifestAsync(departure.Id);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.PassengerOccupancy, Is.EqualTo(50));
        Assert.That(result.PassengerCapacity, Is.EqualTo(500));
    }

    [Test]
    public async Task GetManifestAsync_MapsAllFieldsCorrectly()
    {
        var origin = TestData.CreatePort("Bergen");
        var destination = TestData.CreatePort("Stavanger");
        var route = TestData.CreateRoute("Bergen → Stavanger", origin, destination);
        var trip = TestData.CreateTrip(route);
        var depTime = new DateTime(2026, 6, 1, 8, 0, 0, DateTimeKind.Utc);
        var arrTime = new DateTime(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
        var departure = TestData.CreateDeparture(trip, origin, destination, 200,
            departureTime: depTime, arrivalTime: arrTime);
        var booking = TestData.CreateBooking(departure, "Ola Normann", 4);
        departure.Bookings.Add(booking);

        _db.Ports.AddRange(origin, destination);
        _db.Routes.Add(route);
        _db.Trips.Add(trip);
        _db.Departures.Add(departure);
        _db.Bookings.Add(booking);
        await _db.SaveChangesAsync();

        var result = await _sut.GetManifestAsync(departure.Id);

        Assert.That(result, Is.Not.Null);
        Assert.That(result!.DepartureId, Is.EqualTo(departure.Id));
        Assert.That(result.RouteName, Is.EqualTo("Bergen → Stavanger"));
        Assert.That(result.From.Id, Is.EqualTo(origin.Id));
        Assert.That(result.From.Name, Is.EqualTo("Bergen"));
        Assert.That(result.To.Id, Is.EqualTo(destination.Id));
        Assert.That(result.To.Name, Is.EqualTo("Stavanger"));
        Assert.That(result.PassengerCapacity, Is.EqualTo(200));
        Assert.That(result.PassengerOccupancy, Is.EqualTo(4));
        Assert.That(result.Bookings, Has.Count.EqualTo(1));
        Assert.That(result.Bookings[0].Name, Is.EqualTo("Ola Normann"));
        Assert.That(result.Bookings[0].PassengerCount, Is.EqualTo(4));
    }
}

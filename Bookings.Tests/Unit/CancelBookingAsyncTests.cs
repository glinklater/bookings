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
public class CancelBookingAsyncTests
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
    public async Task CancelBookingAsync_BookingExists_RemovesAndReturnsTrue()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 100,
            ("Alice", 3));
        var bookingId = departure.Bookings.First().Id;

        var result = await _sut.CancelBookingAsync(departure.Id, bookingId);

        Assert.That(result, Is.True);
        var persisted = await _db.Bookings.FindAsync(bookingId);
        Assert.That(persisted, Is.Null);
    }

    [Test]
    public async Task CancelBookingAsync_NonExistentBookingId_ReturnsFalse()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 100);

        var result = await _sut.CancelBookingAsync(departure.Id, Guid.NewGuid());

        Assert.That(result, Is.False);
    }

    [Test]
    public async Task CancelBookingAsync_BookingOnDifferentDeparture_ReturnsFalse()
    {
        var departure1 = await TestData.SeedDepartureWithBookings(_db, capacity: 100,
            ("Alice", 3));
        var departure2 = await TestData.SeedDepartureWithBookings(_db, capacity: 100);
        var bookingOnDeparture1 = departure1.Bookings.First().Id;

        var result = await _sut.CancelBookingAsync(departure2.Id, bookingOnDeparture1);

        Assert.That(result, Is.False);
    }

    [Test]
    public async Task CancelBookingAsync_AfterCancellation_CapacityIsFreed()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 10,
            ("Alice", 7));
        var bookingId = departure.Bookings.First().Id;

        await _sut.CancelBookingAsync(departure.Id, bookingId);

        var departures = await _sut.ListDeparturesAsync();
        var dto = departures.Items.First(d => d.Id == departure.Id);
        Assert.That(dto.PassengerAvailability, Is.EqualTo(10));
    }
}

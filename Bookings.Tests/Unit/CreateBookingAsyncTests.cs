using Bookings;
using Bookings.Contracts;
using Bookings.Options;
using Bookings.Services;
using Bookings.Tests.Unit.Helpers;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace Bookings.Tests.Unit;

[TestFixture]
public class CreateBookingAsyncTests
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
    public async Task CreateBookingAsync_ValidRequest_ReturnsSuccessWithBookingDetails()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 100);
        var request = new BookingCreateRequest("Ola Normann", 3);

        var result = await _sut.CreateBookingAsync(departure.Id, request);

        Assert.That(result, Is.InstanceOf<CreateBookingResult.Success>());
        var success = (CreateBookingResult.Success)result;
        Assert.That(success.Booking.Name, Is.EqualTo("Ola Normann"));
        Assert.That(success.Booking.PassengerCount, Is.EqualTo(3));
        Assert.That(success.Booking.Id, Is.Not.EqualTo(Guid.Empty));
    }

    [Test]
    public async Task CreateBookingAsync_DepartureNotFound_ReturnsDepartureNotFound()
    {
        var result = await _sut.CreateBookingAsync(99999, new BookingCreateRequest("Test", 1));

        Assert.That(result, Is.InstanceOf<CreateBookingResult.DepartureNotFound>());
    }

    [Test]
    public async Task CreateBookingAsync_ZeroPassengerCount_ReturnsInvalidRequest()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 100);

        var result = await _sut.CreateBookingAsync(departure.Id, new BookingCreateRequest("Test", 0));

        Assert.That(result, Is.InstanceOf<CreateBookingResult.InvalidRequest>());
    }

    [Test]
    public async Task CreateBookingAsync_NegativePassengerCount_ReturnsInvalidRequest()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 100);

        var result = await _sut.CreateBookingAsync(departure.Id, new BookingCreateRequest("Test", -5));

        Assert.That(result, Is.InstanceOf<CreateBookingResult.InvalidRequest>());
    }

    [Test]
    public async Task CreateBookingAsync_ExceedsCapacity_ReturnsInsufficientCapacity()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 10,
            ("Existing", 8));

        var result = await _sut.CreateBookingAsync(departure.Id, new BookingCreateRequest("Test", 5));

        Assert.That(result, Is.InstanceOf<CreateBookingResult.InsufficientCapacity>());
        var insufficient = (CreateBookingResult.InsufficientCapacity)result;
        Assert.That(insufficient.Available, Is.EqualTo(2));
        Assert.That(insufficient.Requested, Is.EqualTo(5));
    }

    [Test]
    public async Task CreateBookingAsync_ExactlyMatchesRemainingCapacity_Succeeds()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 10,
            ("Existing", 7));

        var result = await _sut.CreateBookingAsync(departure.Id, new BookingCreateRequest("Exact Fit", 3));

        Assert.That(result, Is.InstanceOf<CreateBookingResult.Success>());
    }

    [Test]
    public async Task CreateBookingAsync_CreatedBooking_HasGuidV7IdAndCreatedAt()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 100);
        var beforeCreate = DateTime.UtcNow;

        var result = await _sut.CreateBookingAsync(departure.Id, new BookingCreateRequest("Test", 1));

        Assert.That(result, Is.InstanceOf<CreateBookingResult.Success>());
        var success = (CreateBookingResult.Success)result;
        Assert.That(success.Booking.Id, Is.Not.EqualTo(Guid.Empty));
        Assert.That(success.Booking.Id.Version, Is.EqualTo(7));

        var persisted = await _db.Bookings.FindAsync(success.Booking.Id);
        Assert.That(persisted, Is.Not.Null);
        Assert.That(persisted!.CreatedAt, Is.GreaterThanOrEqualTo(beforeCreate));
    }

    [Test]
    public async Task CreateBookingAsync_ZeroPassengerCount_ReturnsFieldName()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 100);

        var result = await _sut.CreateBookingAsync(departure.Id, new BookingCreateRequest("Test", 0));

        Assert.That(result, Is.InstanceOf<CreateBookingResult.InvalidRequest>());
        var invalid = (CreateBookingResult.InvalidRequest)result;
        Assert.That(invalid.Field, Is.EqualTo("passengerCount"));
        Assert.That(invalid.Reason, Is.Not.Empty);
    }

    [Test]
    public async Task CreateBookingAsync_EmptyName_ReturnsInvalidRequest()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 100);

        var result = await _sut.CreateBookingAsync(departure.Id, new BookingCreateRequest("", 2));

        Assert.That(result, Is.InstanceOf<CreateBookingResult.InvalidRequest>());
        var invalid = (CreateBookingResult.InvalidRequest)result;
        Assert.That(invalid.Field, Is.EqualTo("name"));
    }

    [Test]
    public async Task CreateBookingAsync_WhitespaceName_ReturnsInvalidRequest()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 100);

        var result = await _sut.CreateBookingAsync(departure.Id, new BookingCreateRequest("   ", 2));

        Assert.That(result, Is.InstanceOf<CreateBookingResult.InvalidRequest>());
        var invalid = (CreateBookingResult.InvalidRequest)result;
        Assert.That(invalid.Field, Is.EqualTo("name"));
    }

    [Test]
    public async Task CreateBookingAsync_OverLengthName_ReturnsInvalidRequest()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 100);
        var longName = new string('A', 201);

        var result = await _sut.CreateBookingAsync(departure.Id, new BookingCreateRequest(longName, 2));

        Assert.That(result, Is.InstanceOf<CreateBookingResult.InvalidRequest>());
        var invalid = (CreateBookingResult.InvalidRequest)result;
        Assert.That(invalid.Field, Is.EqualTo("name"));
    }

    [Test]
    public async Task CreateBookingAsync_MaxLengthName_Succeeds()
    {
        var departure = await TestData.SeedDepartureWithBookings(_db, capacity: 100);
        var maxName = new string('A', 200);

        var result = await _sut.CreateBookingAsync(departure.Id, new BookingCreateRequest(maxName, 1));

        Assert.That(result, Is.InstanceOf<CreateBookingResult.Success>());
    }
}

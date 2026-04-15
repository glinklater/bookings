using System.Diagnostics;
using System.Diagnostics.Metrics;
using Bookings;
using Bookings.Services;
using NSubstitute;

namespace Bookings.Tests.Unit;

[TestFixture]
public class BookingsTelemetryTests
{
    private ActivityListener _activityListener = null!;
    private BookingsTelemetry _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _activityListener = new ActivityListener
        {
            ShouldListenTo = source => source.Name == Constants.Telemetry.ServiceName,
            Sample = (ref ActivityCreationOptions<ActivityContext> _) => ActivitySamplingResult.AllData
        };
        ActivitySource.AddActivityListener(_activityListener);

        _sut = new BookingsTelemetry(Substitute.For<IServiceProvider>());
    }

    [TearDown]
    public void TearDown()
    {
        _sut.Dispose();
        _activityListener.Dispose();
    }

    [Test]
    public void StartListDeparturesActivity_CreatesActivityWithExpectedName()
    {
        using var activity = _sut.StartListDeparturesActivity();

        Assert.That(activity, Is.Not.Null);
        Assert.That(activity!.OperationName, Is.EqualTo("BookingService.ListDepartures"));
    }

    [Test]
    public void StartCreateBookingActivity_CreatesActivityWithExpectedName()
    {
        using var activity = _sut.StartCreateBookingActivity(1, 3);

        Assert.That(activity, Is.Not.Null);
        Assert.That(activity!.OperationName, Is.EqualTo("BookingService.CreateBooking"));
    }

    [Test]
    public void StartCancelBookingActivity_CreatesActivityWithExpectedName()
    {
        using var activity = _sut.StartCancelBookingActivity(1, Guid.NewGuid());

        Assert.That(activity, Is.Not.Null);
        Assert.That(activity!.OperationName, Is.EqualTo("BookingService.CancelBooking"));
    }

    [Test]
    public void StartGetManifestActivity_CreatesActivityWithExpectedName()
    {
        using var activity = _sut.StartGetManifestActivity(1);

        Assert.That(activity, Is.Not.Null);
        Assert.That(activity!.OperationName, Is.EqualTo("BookingService.GetManifest"));
    }

    [Test]
    public void BookingDuration_RecordsMeasurement()
    {
        double? recorded = null;

        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (instrument.Name == Constants.Telemetry.Metrics.BookingDurationMs)
                meterListener.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<double>((instrument, measurement, tags, state) =>
        {
            recorded = measurement;
        });
        listener.Start();

        _sut.BookingDuration.Record(42.5,
            new KeyValuePair<string, object?>(Constants.Telemetry.Tags.Result, "success"));

        Assert.That(recorded, Is.Not.Null);
        Assert.That(recorded, Is.EqualTo(42.5));
    }

    [Test]
    public void DepartureOccupancy_GaugeIsPublished()
    {
        string? publishedName = null;

        using var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, meterListener) =>
        {
            if (instrument.Meter.Name == Constants.Telemetry.ServiceName
                && instrument.Name == Constants.Telemetry.Metrics.DepartureOccupancy)
            {
                publishedName = instrument.Name;
            }
        };
        listener.Start();

        // Create a new instance so InstrumentPublished fires for the gauge
        using var telemetry = new BookingsTelemetry(Substitute.For<IServiceProvider>());

        Assert.That(publishedName, Is.EqualTo(Constants.Telemetry.Metrics.DepartureOccupancy));
    }

    [Test]
    public void Dispose_DisposesActivitySourceAndMeter_WithoutThrowing()
    {
        var telemetry = new BookingsTelemetry(Substitute.For<IServiceProvider>());

        Assert.DoesNotThrow(() => telemetry.Dispose());
    }
}

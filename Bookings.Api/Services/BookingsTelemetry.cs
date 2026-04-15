using System.Diagnostics;
using System.Diagnostics.Metrics;
using Microsoft.EntityFrameworkCore;
using OpenTelemetry;

namespace Bookings.Services;

public sealed class BookingsTelemetry : IDisposable
{
    private readonly IServiceProvider _serviceProvider;

    public ActivitySource ActivitySource { get; }
    public Meter Meter { get; }
    public Histogram<double> BookingDuration { get; }

    public BookingsTelemetry(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;

        ActivitySource = new ActivitySource(Constants.Telemetry.ServiceName);
        Meter = new Meter(Constants.Telemetry.ServiceName);

        BookingDuration = Meter.CreateHistogram<double>(
            Constants.Telemetry.Metrics.BookingDurationMs,
            unit: "ms",
            description: "Duration of CreateBooking operations including transaction");

        Meter.CreateObservableGauge(
            Constants.Telemetry.Metrics.DepartureOccupancy,
            observeValues: ObserveDepartureOccupancy,
            unit: "{ratio}",
            description: "Occupancy ratio (0.0-1.0) per active departure");
    }

    // --- Activity convenience methods ---

    public Activity? StartListDeparturesActivity()
    {
        return ActivitySource.StartActivity("BookingService.ListDepartures");
    }

    public Activity? StartCreateBookingActivity(ulong departureId, int passengerCount)
    {
        var activity = ActivitySource.StartActivity("BookingService.CreateBooking");
        activity?.SetTag(Constants.Telemetry.Tags.DepartureId, departureId);
        activity?.SetTag(Constants.Telemetry.Tags.PassengerCount, passengerCount);
        return activity;
    }

    public Activity? StartCancelBookingActivity(ulong departureId, Guid bookingId)
    {
        var activity = ActivitySource.StartActivity("BookingService.CancelBooking");
        activity?.SetTag(Constants.Telemetry.Tags.DepartureId, departureId);
        activity?.SetTag(Constants.Telemetry.Tags.BookingId, bookingId);
        return activity;
    }

    public Activity? StartGetManifestActivity(ulong departureId)
    {
        var activity = ActivitySource.StartActivity("BookingService.GetManifest");
        activity?.SetTag(Constants.Telemetry.Tags.DepartureId, departureId);
        return activity;
    }

    // --- Observable gauge callbacks ---

    private IEnumerable<Measurement<double>> ObserveDepartureOccupancy()
    {
        // Suppress instrumentation to prevent gauge DB queries from generating
        // their own traces/metrics, which would create a feedback loop.
        using var suppress = SuppressInstrumentationScope.Begin();
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<BookingsDbContext>();

        var now = DateTime.UtcNow;

        var departures = db.Departures
            .Include(d => d.Trip)
                .ThenInclude(t => t.Route)
            .Include(d => d.Bookings)
            .Where(d => d.ArrivalTime > now)
            .ToList();

        var measurements = new List<Measurement<double>>();

        foreach (var departure in departures)
        {
            if (departure.Capacity == 0) continue;

            var occupancy = departure.Bookings.Sum(b => b.PassengerCount);
            var ratio = (double)occupancy / departure.Capacity;

            measurements.Add(new Measurement<double>(ratio,
                new KeyValuePair<string, object?>(Constants.Telemetry.Tags.DepartureId, departure.Id),
                new KeyValuePair<string, object?>(Constants.Telemetry.Tags.RouteName, departure.Trip.Route.Name),
                new KeyValuePair<string, object?>(Constants.Telemetry.Tags.DepartureTime, departure.DepartureTime)));
        }

        return measurements;
    }

    public void Dispose()
    {
        ActivitySource.Dispose();
        Meter.Dispose();
    }
}

using System.Diagnostics;
using Bookings.Contracts;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Bookings.Services;

public partial class BookingService(BookingsDbContext db, BookingsTelemetry telemetry, ILogger<BookingService> logger, IOptionsSnapshot<Options.PaginationOptions> paginationOptions)
{
    public async Task<PagedResponse<DepartureDto>> ListDeparturesAsync(
        string? search = null,
        int? limit = null,
        int? skip = null,
        CancellationToken cancellationToken = default)
    {
        using var activity = telemetry.StartListDeparturesActivity();

        var options = paginationOptions.Get("ListDepartures");
        var resolvedLimit = Math.Clamp(limit ?? options.DefaultLimit, 1, options.MaxLimit);
        var resolvedSkip = Math.Max(skip ?? 0, 0);

        var query = db.Departures
            .Include(d => d.Trip)
                .ThenInclude(t => t.Route)
            .Include(d => d.OriginPort)
            .Include(d => d.DestinationPort)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(d =>
                EF.Functions.Like(d.OriginPort.Name.ToLower(), pattern.ToLower()) ||
                EF.Functions.Like(d.DestinationPort.Name.ToLower(), pattern.ToLower()));
        }

        query = query.OrderByDescending(d => d.DepartureTime);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .Skip(resolvedSkip)
            .Take(resolvedLimit)
            .Select(d => new DepartureDto(
                d.Id,
                d.Trip.Route.Name,
                new PortDto(d.OriginPortId, d.OriginPort.Name),
                new PortDto(d.DestinationPortId, d.DestinationPort.Name),
                d.DepartureTime,
                d.ArrivalTime,
                d.Capacity,
                d.Capacity - d.Bookings.Sum(b => b.PassengerCount)))
            .ToListAsync(cancellationToken);

        activity?.SetTag(Constants.Telemetry.Tags.Result, "success");
        return new PagedResponse<DepartureDto>(items, totalCount, resolvedLimit, resolvedSkip);
    }

    public async Task<CreateBookingResult> CreateBookingAsync(ulong departureId, BookingCreateRequest request, CancellationToken cancellationToken = default)
    {
        using var activity = telemetry.StartCreateBookingActivity(departureId, request.PassengerCount);
        var stopwatch = Stopwatch.StartNew();
        string result = "success";

        try
        {
            if (string.IsNullOrWhiteSpace(request.Name))
            {
                result = "invalid_name";
                LogInvalidPassengerName(departureId);
                return new CreateBookingResult.InvalidRequest("name", "Passenger name is required");
            }

            if (request.Name.Length > 200)
            {
                result = "invalid_name";
                LogInvalidPassengerName(departureId);
                return new CreateBookingResult.InvalidRequest("name", "Passenger name must not exceed 200 characters");
            }

            if (request.PassengerCount <= 0)
            {
                result = "invalid_passenger_count";
                LogInvalidPassengerCount(departureId, request.PassengerCount);
                return new CreateBookingResult.InvalidRequest("passengerCount", "Passenger count must be at least 1");
            }

            await using var transaction = await db.Database
                .BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);

            var departure = await db.Departures
                .Include(d => d.Bookings)
                .FirstOrDefaultAsync(d => d.Id == departureId, cancellationToken);

            if (departure is null)
            {
                result = "departure_not_found";
                LogDepartureNotFound(departureId);
                return new CreateBookingResult.DepartureNotFound();
            }

            var currentOccupancy = departure.Bookings.Sum(b => b.PassengerCount);
            var available = departure.Capacity - currentOccupancy;

            activity?.AddEvent(new ActivityEvent("capacity_checked",
                tags: new ActivityTagsCollection
                {
                    { "capacity.available", available },
                    { "capacity.sufficient", available >= request.PassengerCount }
                }));

            if (available < request.PassengerCount)
            {
                result = "insufficient_capacity";
                LogInsufficientCapacity(departureId, request.PassengerCount);
                return new CreateBookingResult.InsufficientCapacity(available, request.PassengerCount);
            }

            var booking = new Booking
            {
                Id = Guid.CreateVersion7(),
                DepartureId = departureId,
                PassengerName = request.Name,
                PassengerCount = request.PassengerCount,
                CreatedAt = DateTime.UtcNow
            };

            db.Bookings.Add(booking);

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            activity?.SetTag(Constants.Telemetry.Tags.BookingId, booking.Id);
            LogBookingCreated(booking.Id, departureId, request.PassengerCount);

            return new CreateBookingResult.Success(new BookingDto(
                booking.Id,
                booking.PassengerName,
                booking.PassengerCount));
        }
        catch (Exception ex)
        {
            result = "error";
            activity?.SetStatus(ActivityStatusCode.Error, ex.Message);
            throw;
        }
        finally
        {
            stopwatch.Stop();
            activity?.SetTag(Constants.Telemetry.Tags.Result, result);
            telemetry.BookingDuration.Record(stopwatch.Elapsed.TotalMilliseconds,
                new KeyValuePair<string, object?>(Constants.Telemetry.Tags.Result, result));
        }
    }

    public async Task<bool> CancelBookingAsync(ulong departureId, Guid bookingId, CancellationToken cancellationToken = default)
    {
        using var activity = telemetry.StartCancelBookingActivity(departureId, bookingId);

        var booking = await db.Bookings
            .FirstOrDefaultAsync(b => b.Id == bookingId && b.DepartureId == departureId, cancellationToken);

        if (booking is null)
        {
            activity?.SetTag(Constants.Telemetry.Tags.Result, "not_found");
            LogBookingNotFound(bookingId, departureId);
            return false;
        }

        db.Bookings.Remove(booking);
        await db.SaveChangesAsync(cancellationToken);

        activity?.SetTag(Constants.Telemetry.Tags.Result, "success");
        LogBookingCancelled(bookingId, departureId);
        return true;
    }

    public async Task<ManifestDto?> GetManifestAsync(ulong departureId, CancellationToken cancellationToken = default)
    {
        using var activity = telemetry.StartGetManifestActivity(departureId);

        var departure = await db.Departures
            .Include(d => d.Trip)
                .ThenInclude(t => t.Route)
            .Include(d => d.OriginPort)
            .Include(d => d.DestinationPort)
            .Include(d => d.Bookings)
            .FirstOrDefaultAsync(d => d.Id == departureId, cancellationToken);

        if (departure is null)
        {
            activity?.SetTag(Constants.Telemetry.Tags.Found, false);
            activity?.SetTag(Constants.Telemetry.Tags.Result, "departure_not_found");
            LogManifestDepartureNotFound(departureId);
            return null;
        }

        activity?.SetTag(Constants.Telemetry.Tags.Found, true);
        activity?.SetTag(Constants.Telemetry.Tags.Result, "success");

        var totalPassengers = departure.Bookings.Sum(b => b.PassengerCount);

        var manifest = new ManifestDto(
            departure.Id,
            departure.Trip.Route.Name,
            new PortDto(departure.OriginPortId, departure.OriginPort.Name),
            new PortDto(departure.DestinationPortId, departure.DestinationPort.Name),
            departure.Capacity,
            totalPassengers,
            departure.Bookings
                .Select(b => new BookingDto(b.Id, b.PassengerName, b.PassengerCount))
                .ToList());

        LogManifestRetrieved(departureId, totalPassengers);

        return manifest;
    }
}

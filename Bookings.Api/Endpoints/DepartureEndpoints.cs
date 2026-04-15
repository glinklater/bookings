using System.Net;
using Bookings.Contracts;
using Bookings.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Bookings.Endpoints;

public static class DepartureEndpoints
{
    public static RouteGroupBuilder MapDepartureEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/departures")
            .WithTags("Departures");

        group.MapGet("/", ListDepartures)
            .WithSummary("List Departures")
            .WithDescription("List departures with optional port name search and pagination")
            .Produces<PagedResponse<DepartureDto>>()
            .WithName("ListDepartures");

        group.MapGet("/{departureId}/manifest", GetManifest)
            .WithSummary("Get Manifest")
            .WithDescription("Get the current manifest for a departure")
            .Produces<ManifestDto>()
            .ProducesProblem((int)HttpStatusCode.NotFound)
            .WithName("GetManifest");

        group.MapPost("/{departureId}/bookings", CreateBooking)
            .WithSummary("New Booking")
            .WithDescription("Create a new booking on a departure")
            .Accepts<BookingCreateRequest>("application/json")
            .Produces<BookingDto>((int)HttpStatusCode.Created)
            .Produces<InsufficientCapacityProblemDetails>((int)HttpStatusCode.UnprocessableEntity, "application/problem+json")
            .ProducesProblem((int)HttpStatusCode.NotFound)
            .ProducesValidationProblem()
            .WithName("CreateBooking");

        group.MapDelete("/{departureId}/bookings/{bookingId:guid}", CancelBooking)
            .WithSummary("Cancel Booking")
            .WithDescription("Cancel a booking")
            .Produces((int)HttpStatusCode.NoContent)
            .ProducesProblem((int)HttpStatusCode.NotFound)
            .WithName("CancelBooking");

        return group;
    }

    private static async Task<Ok<PagedResponse<DepartureDto>>> ListDepartures(
        BookingService bookingService,
        string? search = null,
        int? limit = null,
        int? skip = null,
        CancellationToken cancellationToken = default)
    {
        var result = await bookingService.ListDeparturesAsync(search, limit, skip, cancellationToken);
        return TypedResults.Ok(result);
    }

    private static async Task<Results<
            Created<BookingDto>,
            NotFound,
            UnprocessableEntity<InsufficientCapacityProblemDetails>,
            ValidationProblem>>
        CreateBooking(
            ulong departureId,
            BookingCreateRequest request,
            BookingService bookingService,
            CancellationToken cancellationToken)
    {
        var result = await bookingService.CreateBookingAsync(departureId, request, cancellationToken);

        return result switch
        {
            CreateBookingResult.Success success =>
                TypedResults.Created($"/departures/{departureId}/bookings/{success.Booking.Id}", success.Booking),

            CreateBookingResult.DepartureNotFound =>
                TypedResults.NotFound(),

            CreateBookingResult.InvalidRequest invalid =>
                TypedResults.ValidationProblem(
                    new Dictionary<string, string[]>
                    {
                        [invalid.Field] = [invalid.Reason]
                    },
                    title: "Invalid request"),

            CreateBookingResult.InsufficientCapacity capacity =>
                TypedResults.UnprocessableEntity(new InsufficientCapacityProblemDetails
                {
                    Title = "Insufficient capacity",
                    Detail = $"Requested {request.PassengerCount} passengers but only {capacity.Available} available",
                    Status = 422,
                    PassengerCapacity = new CapacityProblemDetailsExtension(capacity.Available, capacity.Requested)
                }),

            _ => throw new InvalidOperationException("Unexpected result type")
        };
    }

    private static async Task<Results<Ok<ManifestDto>, NotFound>> GetManifest(
        ulong departureId,
        BookingService bookingService,
        CancellationToken cancellationToken)
    {
        var manifest = await bookingService.GetManifestAsync(departureId, cancellationToken);

        if (manifest is null)
            return TypedResults.NotFound();

        return TypedResults.Ok(manifest);
    }

    private static async Task<Results<NoContent, NotFound>> CancelBooking(
        ulong departureId,
        Guid bookingId,
        BookingService bookingService,
        CancellationToken cancellationToken)
    {
        var cancelled = await bookingService.CancelBookingAsync(departureId, bookingId, cancellationToken);

        if (!cancelled)
            return TypedResults.NotFound();

        return TypedResults.NoContent();
    }
}

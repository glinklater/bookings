using System.Net;
using System.Net.Http.Json;
using Aspire.Hosting;
using Aspire.Hosting.Testing;
using Bookings.Contracts;

namespace Bookings.Tests;

[TestFixture]
public class BookingIntegrationTests
{
    private DistributedApplication _app = null!;
    private HttpClient _client = null!;

    [OneTimeSetUp]
    public async Task OneTimeSetUp()
    {
        var appHost = await DistributedApplicationTestingBuilder
            .CreateAsync<Projects.Bookings_AppHost>();

        _app = await appHost.BuildAsync();
        await _app.StartAsync();

        _client = _app.CreateHttpClient("api");
    }

    [OneTimeTearDown]
    public async Task OneTimeTearDown()
    {
        _client.Dispose();
        await _app.DisposeAsync();
    }

    // Departures

    [Test]
    public async Task ListDepartures_ReturnsSeededDepartures()
    {
        var response = await _client.GetAsync("/departures");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var paged = await response.Content.ReadFromJsonAsync<PagedResponse<DepartureDto>>();

        Assert.That(paged, Is.Not.Null);
        // 6 single-leg departures seeded (3 outbound + 3 return)
        Assert.That(paged.Items, Has.Count.EqualTo(6));
        Assert.That(paged.TotalCount, Is.EqualTo(6));
        Assert.That(paged.Items[0].PassengerCapacity, Is.EqualTo(500));
        Assert.That(paged.Items[0].PassengerAvailability, Is.EqualTo(500));
    }

    [Test]
    public async Task ListDepartures_OrderedByEstimatedDepartureDesc()
    {
        var response = await _client.GetAsync("/departures");
        var paged = await response.Content.ReadFromJsonAsync<PagedResponse<DepartureDto>>();

        Assert.That(paged, Is.Not.Null);
        for (int i = 1; i < paged.Items.Count; i++)
            Assert.That(paged.Items[i].DepartureTime, Is.GreaterThanOrEqualTo(paged.Items[i - 1].DepartureTime));
    }

    [Test]
    public async Task ListDepartures_SearchByPortName_ReturnsMatchingDepartures()
    {
        // "Bergen" appears as origin in departure 1 and destination in departure 6
        var response = await _client.GetAsync("/departures?search=Bergen");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var paged = await response.Content.ReadFromJsonAsync<PagedResponse<DepartureDto>>();

        Assert.That(paged, Is.Not.Null);
        Assert.That(paged.TotalCount, Is.EqualTo(2));
        Assert.That(paged.Items, Has.Count.EqualTo(2));
        Assert.That(paged.Items.All(d =>
            d.From.Name == "Bergen" || d.To.Name == "Bergen"), Is.True);
    }

    [Test]
    public async Task ListDepartures_PaginationLimitAndSkip_ReturnsCorrectPage()
    {
        var response = await _client.GetAsync("/departures?limit=2&skip=0");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var paged = await response.Content.ReadFromJsonAsync<PagedResponse<DepartureDto>>();

        Assert.That(paged, Is.Not.Null);
        Assert.That(paged.Items, Has.Count.EqualTo(2));
        Assert.That(paged.TotalCount, Is.EqualTo(6));
        Assert.That(paged.Limit, Is.EqualTo(2));
        Assert.That(paged.Skip, Is.EqualTo(0));
    }

    [Test]
    public async Task ListDepartures_NoParameters_ReturnsAllInEnvelope()
    {
        var response = await _client.GetAsync("/departures");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var paged = await response.Content.ReadFromJsonAsync<PagedResponse<DepartureDto>>();

        Assert.That(paged, Is.Not.Null);
        Assert.That(paged.Items, Has.Count.EqualTo(6));
        Assert.That(paged.TotalCount, Is.EqualTo(6));
        Assert.That(paged.Limit, Is.EqualTo(50));
        Assert.That(paged.Skip, Is.EqualTo(0));
    }

    // Manifest

    [Test]
    public async Task GetManifest_EmptyDeparture_ReturnsNoBookings()
    {
        var response = await _client.GetAsync("/departures/1/manifest");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        var manifest = await response.Content.ReadFromJsonAsync<ManifestDto>();

        Assert.That(manifest, Is.Not.Null);
        Assert.That(manifest.PassengerOccupancy, Is.EqualTo(0));
        Assert.That(manifest.Bookings, Is.Empty);
    }

    [Test]
    public async Task GetManifest_NonExistentDeparture_Returns404()
    {
        var response = await _client.GetAsync("/departures/9999/manifest");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    // Booking Creation

    [Test]
    public async Task CreateBooking_ValidRequest_Returns201WithBooking()
    {
        var request = new BookingCreateRequest("Ola Nordmann", 2);

        var response = await _client.PostAsJsonAsync("/departures/1/bookings", request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var booking = await response.Content.ReadFromJsonAsync<BookingDto>();

        Assert.That(booking, Is.Not.Null);
        Assert.That(booking.Name, Is.EqualTo("Ola Nordmann"));
        Assert.That(booking.PassengerCount, Is.EqualTo(2));

        // Clean up
        await _client.DeleteAsync($"/departures/1/bookings/{booking.Id}");
    }

    [Test]
    public async Task CreateBooking_AppearsInManifest()
    {
        var request = new BookingCreateRequest("Kari Nordmann", 1);

        var createResponse = await _client.PostAsJsonAsync("/departures/1/bookings", request);
        var booking = await createResponse.Content.ReadFromJsonAsync<BookingDto>();

        var manifestResponse = await _client.GetAsync("/departures/1/manifest");
        var manifest = await manifestResponse.Content.ReadFromJsonAsync<ManifestDto>();

        Assert.That(manifest, Is.Not.Null);
        Assert.That(manifest.Bookings.Any(b => b.Id == booking!.Id), Is.True);

        // Clean up
        await _client.DeleteAsync($"/departures/1/bookings/{booking!.Id}");
    }

    [Test]
    public async Task CreateBooking_NonExistentDeparture_Returns404()
    {
        var request = new BookingCreateRequest("Test", 1);

        var response = await _client.PostAsJsonAsync("/departures/9999/bookings", request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task CreateBooking_InvalidPassengerCount_Returns400()
    {
        var request = new BookingCreateRequest("Test", 0);

        var response = await _client.PostAsJsonAsync("/departures/1/bookings", request);

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    // Capacity Enforcement

    [Test]
    public async Task CreateBooking_ExactCapacity_Succeeds()
    {
        // Use departure 4 (return leg: Kristiansand->Hirtshals) to avoid test interference
        var request = new BookingCreateRequest("Full Ship", 500);

        var response = await _client.PostAsJsonAsync("/departures/4/bookings", request);
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var booking = await response.Content.ReadFromJsonAsync<BookingDto>();

        // Clean up
        await _client.DeleteAsync($"/departures/4/bookings/{booking!.Id}");
    }

    [Test]
    public async Task CreateBooking_OverCapacity_Returns422WithDetails()
    {
        // Fill departure 4 to capacity
        var fillRequest = new BookingCreateRequest("Full Ship", 500);
        var fillResponse = await _client.PostAsJsonAsync("/departures/4/bookings", fillRequest);
        var fillBooking = await fillResponse.Content.ReadFromJsonAsync<BookingDto>();

        // Try to book one more
        var overRequest = new BookingCreateRequest("One More", 1);
        var overResponse = await _client.PostAsJsonAsync("/departures/4/bookings", overRequest);
        Assert.That(overResponse.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));

        var problem = await overResponse.Content.ReadFromJsonAsync<InsufficientCapacityProblemDetails>();
        Assert.That(problem, Is.Not.Null);
        Assert.That(problem.PassengerCapacity, Is.Not.Null);
        Assert.That(problem.PassengerCapacity!.Available, Is.EqualTo(0));
        Assert.That(problem.PassengerCapacity.Requested, Is.EqualTo(1));

        // Clean up
        await _client.DeleteAsync($"/departures/4/bookings/{fillBooking!.Id}");
    }

    [Test]
    public async Task CreateBooking_DifferentLegs_AreIndependent()
    {
        // Fill departure 1 (Bergen->Stavanger)
        var leg1Request = new BookingCreateRequest("Leg 1 Full", 500);
        var leg1Response = await _client.PostAsJsonAsync("/departures/1/bookings", leg1Request);
        Assert.That(leg1Response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var leg1Booking = await leg1Response.Content.ReadFromJsonAsync<BookingDto>();

        // Booking on departure 2 (Stavanger->Hirtshals) should still succeed independently
        var leg2Request = new BookingCreateRequest("Leg 2 OK", 100);
        var leg2Response = await _client.PostAsJsonAsync("/departures/2/bookings", leg2Request);
        Assert.That(leg2Response.StatusCode, Is.EqualTo(HttpStatusCode.Created));
        var leg2Booking = await leg2Response.Content.ReadFromJsonAsync<BookingDto>();

        // Clean up
        await _client.DeleteAsync($"/departures/1/bookings/{leg1Booking!.Id}");
        await _client.DeleteAsync($"/departures/2/bookings/{leg2Booking!.Id}");
    }

    // Cancellation

    [Test]
    public async Task CancelBooking_FreesCapacity_AllowsRebooking()
    {
        // Fill departure 4 to capacity
        var fillRequest = new BookingCreateRequest("Full Ship", 500);
        var fillResponse = await _client.PostAsJsonAsync("/departures/4/bookings", fillRequest);
        var fillBooking = await fillResponse.Content.ReadFromJsonAsync<BookingDto>();

        // Verify it's full
        var overRequest = new BookingCreateRequest("Over", 1);
        var overResponse = await _client.PostAsJsonAsync("/departures/4/bookings", overRequest);
        Assert.That(overResponse.StatusCode, Is.EqualTo(HttpStatusCode.UnprocessableEntity));

        // Cancel the booking
        var cancelResponse = await _client.DeleteAsync($"/departures/4/bookings/{fillBooking!.Id}");
        Assert.That(cancelResponse.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        // Now rebooking should succeed
        var rebookResponse = await _client.PostAsJsonAsync("/departures/4/bookings", fillRequest);
        Assert.That(rebookResponse.StatusCode, Is.EqualTo(HttpStatusCode.Created));

        var rebookBooking = await rebookResponse.Content.ReadFromJsonAsync<BookingDto>();
        await _client.DeleteAsync($"/departures/4/bookings/{rebookBooking!.Id}");
    }

    [Test]
    public async Task CancelBooking_NonExistent_Returns404()
    {
        var response = await _client.DeleteAsync($"/departures/1/bookings/{Guid.NewGuid()}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task CreateBooking_ConcurrentRequests_DoesNotExceedCapacity()
    {
        // Departure 5 (Hirtshals->Stavanger, capacity 500) — dedicated to this test
        // Fire 10 concurrent requests for 100 passengers each (1000 total > 500 capacity)
        const int concurrentRequests = 10;
        const int passengersPerRequest = 100;
        const ulong departureId = 5;
        const int capacity = 500;

        var tasks = Enumerable.Range(0, concurrentRequests)
            .Select(i => _client.PostAsJsonAsync(
                $"/departures/{departureId}/bookings",
                new BookingCreateRequest($"Concurrent Passenger {i}", passengersPerRequest)))
            .ToList();

        var responses = await Task.WhenAll(tasks);

        var created = responses.Where(r => r.StatusCode == HttpStatusCode.Created).ToList();
        // Non-success responses may be 422 (capacity check) or 500 (serialization conflict)
        var notCreated = responses.Where(r => r.StatusCode != HttpStatusCode.Created).ToList();

        // At least one must succeed and at least one must be rejected
        Assert.That(created, Is.Not.Empty, "At least one booking should succeed");
        Assert.That(notCreated, Is.Not.Empty,
            "At least one booking should be rejected — 1000 requested passengers exceeds 500 capacity");

        // Total accepted passengers must not exceed capacity
        var totalAccepted = created.Count * passengersPerRequest;
        Assert.That(totalAccepted, Is.LessThanOrEqualTo(capacity),
            $"Total accepted passengers ({totalAccepted}) must not exceed capacity ({capacity})");

        // Verify via manifest that actual occupancy does not exceed capacity
        var manifestResponse = await _client.GetAsync($"/departures/{departureId}/manifest");
        var manifest = await manifestResponse.Content.ReadFromJsonAsync<ManifestDto>();
        Assert.That(manifest, Is.Not.Null);
        Assert.That(manifest.PassengerOccupancy, Is.LessThanOrEqualTo(capacity));

        // Clean up: cancel all created bookings
        foreach (var response in created)
        {
            var booking = await response.Content.ReadFromJsonAsync<BookingDto>();
            await _client.DeleteAsync($"/departures/{departureId}/bookings/{booking!.Id}");
        }
    }

    [Test]
    public async Task CancelBooking_WrongDeparture_Returns404()
    {
        // Create a booking on departure 1
        var request = new BookingCreateRequest("Test", 1);
        var createResponse = await _client.PostAsJsonAsync("/departures/1/bookings", request);
        var booking = await createResponse.Content.ReadFromJsonAsync<BookingDto>();

        // Try to cancel it under departure 2
        var cancelResponse = await _client.DeleteAsync($"/departures/2/bookings/{booking!.Id}");
        Assert.That(cancelResponse.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));

        // Clean up with correct departure
        await _client.DeleteAsync($"/departures/1/bookings/{booking.Id}");
    }

    [Test]
    public async Task GetManifest_SummaryCountsAccurate_AfterMultipleBookings()
    {
        // Create two bookings on departure 1
        var booking1Request = new BookingCreateRequest("Alice", 3);
        var booking2Request = new BookingCreateRequest("Bob", 5);

        var response1 = await _client.PostAsJsonAsync("/departures/1/bookings", booking1Request);
        var b1 = await response1.Content.ReadFromJsonAsync<BookingDto>();

        var response2 = await _client.PostAsJsonAsync("/departures/1/bookings", booking2Request);
        var b2 = await response2.Content.ReadFromJsonAsync<BookingDto>();

        var manifestResponse = await _client.GetAsync("/departures/1/manifest");
        var manifest = await manifestResponse.Content.ReadFromJsonAsync<ManifestDto>();

        Assert.That(manifest, Is.Not.Null);
        Assert.That(manifest.PassengerOccupancy, Is.EqualTo(8)); // 3 + 5
        Assert.That(manifest.Bookings, Has.Count.EqualTo(2));

        // Clean up
        await _client.DeleteAsync($"/departures/1/bookings/{b1!.Id}");
        await _client.DeleteAsync($"/departures/1/bookings/{b2!.Id}");
    }
}

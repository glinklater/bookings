namespace Bookings;

public static class Constants
{
    public const string MigrateFlag = "--migrate";

    public static class Database
    {
        public const string ConnectionStringName = "bookings";
    }

    public static class OpenApi
    {
        public const string OpenApiDocumentName = "v1alpha1";
    }

    public static class Health
    {
        public const string HealthEndpointPath = "/healthz";
        public const string AlivenessEndpointPath = "/alive";
        public const string ReadinessEndpointPath = "/ready";
    }

    public static class Telemetry
    {
        public const string ServiceName = "Bookings.Api";

        public static class Metrics
        {
            public const string DepartureOccupancy = "bookings.departure.occupancy";
            public const string BookingDurationMs = "bookings.booking.duration_ms";
        }

        public static class Tags
        {
            public const string DepartureId = "booking.departure.id";
            public const string DepartureTime = "booking.departure.time";
            public const string RouteName = "booking.route.name";
            public const string BookingId = "booking.id";
            public const string PassengerCount = "booking.passenger.count";
            public const string Result = "booking.result";
            public const string Found = "booking.found";
        }
    }
}

namespace Bookings.Api;

public static class Constants
{
    public static class OpenApi
    {
        public const string OpenApiDocumentName = "v1alpha1";
    }

    public static class Health
    {
        public const string HealthEndpointPath = "/healthz";
        public const string AlivenessEndpointPath = "/alive";
    }
}

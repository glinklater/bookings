var builder = DistributedApplication.CreateBuilder(args);

var api = builder
    .AddProject<Projects.Bookings_Api>("api")
    .WithUrls(urls => urls.Urls.Clear())
    .WithUrlForEndpoint("http", endpoint => new ResourceUrlAnnotation()
    {
        DisplayText = $"[{endpoint.EndpointName}] Docs",
        Url = $"http://localhost:{endpoint.TargetPort ?? endpoint.Port}/docs"
    });

api.WithHttpHealthCheck(
    () => api.Resource.GetEndpoints().First(a => a.EndpointName.EndsWith("metrics")),
    "/healthz");

builder.Build().Run();

var builder = DistributedApplication.CreateBuilder(args);

var postgres = builder
    .AddPostgres("postgres")
    .WithHostPort(8765)
    .WithEndpointProxySupport(false)
    .WithImage("postgres:18")
    .WithImagePullPolicy(ImagePullPolicy.Always);
var database = postgres.AddDatabase("bookings");

var migrations = builder
    .AddProject<Projects.Bookings_Api>("migrations")
    .WaitFor(database)
    .WithReference(database)
    .WithArgs("--migrate");

var api = builder
    .AddProject<Projects.Bookings_Api>("api")
    .WithReference(database)
    .WaitFor(database)
    .WaitForCompletion(migrations)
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

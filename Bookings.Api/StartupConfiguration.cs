using Bookings.OpenApi;
using Bookings.Services;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Scalar.AspNetCore;

namespace Bookings;

public static class StartupConfiguration
{
    extension<TBuilder>(TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        public TBuilder AddServiceDefaults()
        {
            builder
                .ConfigureAppOpenApi()
                .ConfigureAppOpenTelemetry()
                .AddNpgsql()
                .AddDefaultHealthChecks();

            builder.Services.AddProblemDetails();

            builder.Services
                .AddOptions<Options.PaginationOptions>("ListDepartures")
                .BindConfiguration("Pagination:ListDepartures");

            return builder;
        }

        public TBuilder ConfigureAppOpenApi()
        {
            builder.Services
                .AddOpenApi(Constants.OpenApi.OpenApiDocumentName, options =>
                {
                    options.AddSchemaTransformer<MetadataSchemaTransformer>();
                });

            builder.Services
                .AddOptions<ScalarOptions>()
                .BindConfiguration("Scalar");

            return builder;
        }

        public TBuilder ConfigureAppOpenTelemetry()
        {
            builder.Services.AddSingleton<BookingsTelemetry>();

            builder.Logging.AddOpenTelemetry(logging =>
            {
                logging.IncludeFormattedMessage = true;
                logging.IncludeScopes = true;
            });

            builder.Services.AddOpenTelemetry()
                .WithMetrics(static metrics =>
                {
                    metrics
                        .AddHttpClientInstrumentation()
                        .AddRuntimeInstrumentation()
                        .AddNpgsqlInstrumentation()
                        .AddAspNetCoreInstrumentation()
                        .AddMeter(Constants.Telemetry.ServiceName);
                })
                .WithTracing(tracing =>
                {
                    if (builder.Environment.IsDevelopment())
                    {
                        tracing.SetSampler(new AlwaysOnSampler());
                    }

                    tracing
                        .AddNpgsql()
                        .AddEntityFrameworkCoreInstrumentation()
                        .AddHttpClientInstrumentation()
                        .AddAspNetCoreInstrumentation()
                        .AddSource(Constants.Telemetry.ServiceName);
                });

            if (!string.IsNullOrWhiteSpace(builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"]))
            {
                builder.Services.Configure<OpenTelemetryLoggerOptions>(
                    logging => logging.AddOtlpExporter());
                builder.Services.ConfigureOpenTelemetryMeterProvider(
                    metrics => metrics.AddOtlpExporter());
                builder.Services.ConfigureOpenTelemetryTracerProvider(
                    tracing => tracing.AddOtlpExporter());
            }

            return builder;
        }

        public TBuilder AddDefaultHealthChecks()
        {
            builder.Services.AddHealthChecks()
                .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"])
                .AddDbContextCheck<BookingsDbContext>("database", tags: ["ready"]);

            return builder;
        }

        public TBuilder AddNpgsql()
        {
            builder.AddNpgsqlDataSource(
                Constants.Database.ConnectionStringName,
                BookingsDbContext.ConfigureNpgsql,
                BookingsDbContext.ConfigureDataSource);

            builder.Services.AddDbContext<BookingsDbContext>(options =>
                BookingsDbContext.DefaultOptions((DbContextOptionsBuilder<BookingsDbContext>)options));

            return builder;
        }
    }

    extension(WebApplication app)
    {
        public WebApplication UseDefaultMiddleware()
        {
            app.UseExceptionHandler();
            app.UseStatusCodePages();

            return app;
        }

        public WebApplication MapDefaultEndpoints()
        {
            var health = app.MapGroup(Constants.Health.HealthEndpointPath);
            health.MapHealthChecks("/");
            health.MapHealthChecks(Constants.Health.AlivenessEndpointPath,
                new HealthCheckOptions()
                {
                    Predicate = r => r.Tags.Contains("live"),
                });
            health.MapHealthChecks(Constants.Health.ReadinessEndpointPath,
                new HealthCheckOptions()
                {
                    Predicate = r => r.Tags.Contains("ready"),
                });


            app.MapOpenApi("/docs/{documentName}.json");
            app.MapScalarApiReference("/docs", options =>
                options.AddDocument(Constants.OpenApi.OpenApiDocumentName, "Bookings API v1alpha1", isDefault: true));

            return app;
        }

        public async Task RunMigrationsAsync(CancellationToken cancellationToken = default)
        {
            using var scope = app.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<BookingsDbContext>();
            var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
            await db.Database.MigrateAsync(cancellationToken);
            logger.LogInformation("Migrations complete");
        }
    }
}

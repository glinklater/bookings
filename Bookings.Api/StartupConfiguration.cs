using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Trace;
using Scalar.AspNetCore;

namespace Bookings.Api;

public static class StartupConfiguration
{
    extension<TBuilder>(TBuilder builder) where TBuilder : IHostApplicationBuilder
    {
        public TBuilder AddServiceDefaults()
        {
            builder
                .ConfigureAppOpenApi()
                .ConfigureAppOpenTelemetry()
                .AddDefaultHealthChecks();

            return builder;
        }

        public TBuilder ConfigureAppOpenApi()
        {
            builder.Services
                .AddOpenApi(Constants.OpenApi.OpenApiDocumentName);

            builder.Services
                .AddOptions<ScalarOptions>()
                .BindConfiguration("Scalar");

            return builder;
        }

        public TBuilder ConfigureAppOpenTelemetry()
        {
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
                        .AddAspNetCoreInstrumentation();
                })
                .WithTracing(tracing =>
                {
                    if (builder.Environment.IsDevelopment())
                    {
                        tracing.SetSampler(new AlwaysOnSampler());
                    }

                    tracing
                        .AddHttpClientInstrumentation()
                        .AddAspNetCoreInstrumentation();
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
                .AddCheck("self", () => HealthCheckResult.Healthy(), ["live"]);

            return builder;
        }
    }

    extension(WebApplication app)
    {
        public WebApplication MapDefaultEndpoints()
        {
            var health = app.MapGroup(Constants.Health.HealthEndpointPath)
                .RequireHost("*:8081");

            health.MapHealthChecks("/");
            health.MapHealthChecks(Constants.Health.AlivenessEndpointPath,
                    new HealthCheckOptions()
                    {
                        Predicate = r => r.Tags.Contains("live"),
                    });

            app.MapOpenApi("/docs/{documentName}.json");
            app.MapScalarApiReference("/docs", options =>
                options.AddDocument(Constants.OpenApi.OpenApiDocumentName, "Bookings API v1alpha1", isDefault: true));

            return app;
        }
    }
}

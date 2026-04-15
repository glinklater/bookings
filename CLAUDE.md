# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

Ferry booking management API (demo). Passengers create bookings; operators view manifests. Built with ASP.NET Core 10.0 and .NET Aspire for local development orchestration.

## Build & Run Commands

```bash
# Build the solution
dotnet build Bookings.slnx

# Run the API via Aspire (preferred for local dev — gives you dashboard, tracing, health checks)
dotnet run --project Bookings.AppHost

# Run the API standalone
dotnet run --project Bookings.Api

# Run tests
dotnet test Bookings.Tests

# Run a single test by name
dotnet test Bookings.Tests --filter "FullyQualifiedName~TestMethodName"

# Docker Compose (API + Aspire Dashboard)
docker compose up --build
```

## Key URLs (Local Development)

- **API:** http://localhost:8080
- **API Docs (Scalar):** http://localhost:8080/docs
- **Health:** http://localhost:8081/healthz
- **Aspire Dashboard:** http://localhost:18888 (docker-compose) or auto-assigned (dotnet run)

## Architecture

**Solution structure:** `Bookings.slnx` with three projects:

- **Bookings.Api** — ASP.NET Core API. Entry point is `Program.cs`; all service registration (OpenAPI, OpenTelemetry, health checks) lives in `StartupConfiguration.cs` using C# 13 extension blocks.
- **Bookings.AppHost** — Aspire orchestrator for local dev. Wires the API project with dashboard URLs and health check probes. Not deployed to production.
- **Bookings.Tests** — NUnit 4 test project with unit and integration tests.

**Key patterns:**

- `StartupConfiguration.cs` uses C# 13 `extension` syntax (not traditional `static` extension methods) to group `IHostApplicationBuilder` and `WebApplication` extensions.
- Dual-port Kestrel: port 8080 serves API traffic, port 8081 serves health/metrics endpoints (host-restricted via `RequireHost("*:8081")`).
- OpenTelemetry exports (traces, metrics, logs) activate only when `OTEL_EXPORTER_OTLP_ENDPOINT` is set.
- Scalar UI is configured via `appsettings.json` under the `"Scalar"` section using options binding.
- OpenAPI document name is `v1alpha1` (defined in `Constants.cs`).

## Testing

- Framework: NUnit 4.3 with coverlet for coverage
- **Unit tests (33):** SQLite-backed tests for all `BookingService` methods and `BookingsTelemetry`, using `TestBookingsDbContext` to strip Npgsql-specific annotations
- **Integration tests (16):** Full Aspire `DistributedApplicationTestingBuilder` tests against real PostgreSQL, covering all endpoints, capacity enforcement, concurrency, and multi-leg independence
- Test helpers: `TestData` factory methods in `Bookings.Tests/Unit/Helpers/`

## Docker

Multi-stage Dockerfile in `Bookings.Api/Dockerfile`. The compose file runs the API alongside the Aspire Dashboard container for observability.

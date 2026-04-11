# Bookings API

> A demo API for managing ferry bookings. 

A ferry operator must manage bookings and capacity for their fleet between Norway and Denmark. The booking system must allow passengers to create bookings and operators to view the manifest.

## Features

- Capacity management for ferries between Norway and Denmark
- Passenger booking creation
- Operator manifest viewing
- OpenTelemetry observability (traces, metrics, logs)
- Interactive API documentation via Scalar

## Table of Contents

- [Configuration](#configuration)
- [Docker Compose](#docker-compose)
- [Structure](#structure)
- [Install](#install)
- [Contributing](#contributing)
- [License](#license)

## Configuration

The API runs on two ports configured via Kestrel in `appsettings.json`:

| Port | Purpose                                     |
|------|---------------------------------------------|
| 8080 | API traffic and documentation               |
| 8081 | Health checks and metrics (host-restricted) |

### Environment Variables

| Variable                              | Description                                                                                       |
|---------------------------------------|---------------------------------------------------------------------------------------------------|
| `OTEL_EXPORTER_OTLP_ENDPOINT`         | OpenTelemetry collector endpoint. When set, enables export of traces, metrics, and logs via OTLP. |
| `OTEL_EXPORTER_OTLP_TRACES_PROTOCOL`  | OTLP transport protocol (e.g. `grpc`).                                                            |
| `OTEL_SERVICE_NAME`                   | Service name reported to the telemetry collector.                                                 |
| `ASPNETCORE_FORWARDEDHEADERS_ENABLED` | Set to `true` when running behind a reverse proxy.                                                |

## Docker Compose

Run the API and Aspire Dashboard together:

```bash
docker compose up --build
```

| Service           | URL                        |
|-------------------|----------------------------|
| API Documentation | http://localhost:8080/docs |
| Aspire Dashboard  | http://localhost:18888     |

The Aspire Dashboard receives OpenTelemetry data from the API, providing distributed traces, metrics, and structured logs.

## Structure

This repository contains three projects:

- `Bookings.Api` &mdash; main .NET Core API for booking management.
- `Bookings.AppHost` &mdash; Aspire AppHost for local development.
- `Bookings.Tests` &mdash; unit and integration tests for the application.

Although we use Aspire for development and local monitoring, the API can be run in any .NET Core compatible environment.

## Install

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- .NET Aspire tool

Install the Aspire tool:

```bash
# You can install the tool globally or locally
dotnet tool install aspire.cli [--global]
```

### Build

```bash
git clone https://github.com/glinklater/Bookings.git
cd Bookings
dotnet restore Bookings.slnx
dotnet build Bookings.slnx
```

## Development

Start the application via the Aspire AppHost:

```bash
dotnet run --project Bookings.AppHost
```

This launches the API and opens the Aspire Dashboard, which provides:

- **Resource Monitoring** &mdash; a dashboard for viewing and managing the API's resources.
- **Distributed tracing** &mdash; end-to-end request traces with automatic instrumentation for HTTP clients and ASP.NET Core.
- **Metrics** &mdash; runtime, HTTP, and ASP.NET Core metrics collected via OpenTelemetry.
- **Structured logs** &mdash; formatted log entries with scopes, searchable in the dashboard.
- **Resource links** &mdash; direct links to the API documentation and health endpoints.
- **Health checks** &mdash; the dashboard monitors the API's `/healthz` endpoint on the metrics port, giving live health status during development.

When running the Aspire AppHost locally, you can retrieve the access token from the console output.

To run tests:

```bash
dotnet test Bookings.Tests
```

## Contributing

PRs accepted. All contributions must pass all linters, style requirements, and static code analysis to be considered.

Small note: If editing the README, please conform to the [standard-readme](https://github.com/RichardLitt/standard-readme) specification.

## License

Copyright &copy; 2026 [Greg Linklater](https://github.com/glinklater)

Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the "Software"), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.

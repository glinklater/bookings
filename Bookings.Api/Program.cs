using Bookings.Endpoints;
using Bookings.Services;

namespace Bookings;

public class Program
{
    public static void Main(string[] args)
    {
        MainAsync(args).Wait();
    }

    private static async Task MainAsync(string[] args)
    {
        var builder = WebApplication.CreateBuilder(args);

        builder.AddServiceDefaults();

        // Add services
        builder.Services
            .AddSingleton<BookingsTelemetry>()
            .AddScoped<BookingService>();

        var app = builder.Build();

        if (args.Contains(Constants.MigrateFlag))
        {
            await app.RunMigrationsAsync();
            Environment.Exit(0);
        }

        app.UseDefaultMiddleware();
        app.MapDefaultEndpoints();

        // Map endpoints
        app.MapDepartureEndpoints();

        // Seed data
        await SeedData.SeedAsync(app.Services);

        await app.RunAsync();
    }
}

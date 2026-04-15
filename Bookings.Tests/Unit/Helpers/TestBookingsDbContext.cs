using Bookings;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Bookings.Tests.Unit.Helpers;

/// <summary>
/// SQLite-compatible override of BookingsDbContext for unit tests.
/// Removes Npgsql-specific model annotations (UseIdentityByDefaultColumn,
/// HasPostgresExtension, postgres column types) that are incompatible with SQLite.
/// </summary>
public class TestBookingsDbContext(DbContextOptions<BookingsDbContext> options) : BookingsDbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var uintConverter = new ValueConverter<uint, int>(
            v => (int)v,
            v => (uint)v);
        var ulongConverter = new ValueConverter<ulong, long>(
            v => (long)v,
            v => (ulong)v);

        // Port
        modelBuilder.Entity<Port>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasConversion(uintConverter).ValueGeneratedNever();
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
        });

        // Route
        modelBuilder.Entity<Route>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasConversion(uintConverter).ValueGeneratedNever();
            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
        });

        // RoutePort (composite key)
        modelBuilder.Entity<RoutePort>(entity =>
        {
            entity.HasKey(e => new { e.RouteId, e.PortId });
            entity.Property(e => e.RouteId).HasConversion(uintConverter);
            entity.Property(e => e.PortId).HasConversion(uintConverter);

            entity.HasOne(e => e.Route)
                .WithMany(r => r.RoutePorts)
                .HasForeignKey(e => e.RouteId);
            entity.HasOne(e => e.Port)
                .WithMany(p => p.RoutePorts)
                .HasForeignKey(e => e.PortId);
        });

        // Trip
        modelBuilder.Entity<Trip>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasConversion(ulongConverter).ValueGeneratedNever();
            entity.Property(e => e.RouteId).HasConversion(uintConverter);

            entity.HasOne(e => e.Route)
                .WithMany(r => r.Trips)
                .HasForeignKey(e => e.RouteId);
        });

        // Departure
        modelBuilder.Entity<Departure>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasConversion(ulongConverter).ValueGeneratedNever();
            entity.Property(e => e.TripId).HasConversion(ulongConverter);
            entity.Property(e => e.OriginPortId).HasConversion(uintConverter);
            entity.Property(e => e.DestinationPortId).HasConversion(uintConverter);

            entity.HasOne(e => e.Trip)
                .WithMany(t => t.Departures)
                .HasForeignKey(e => e.TripId);
            entity.HasOne(e => e.OriginPort)
                .WithMany()
                .HasForeignKey(e => e.OriginPortId)
                .OnDelete(DeleteBehavior.Restrict);
            entity.HasOne(e => e.DestinationPort)
                .WithMany()
                .HasForeignKey(e => e.DestinationPortId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Booking
        modelBuilder.Entity<Booking>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.DepartureId).HasConversion(ulongConverter);
            entity.Property(e => e.PassengerName).HasMaxLength(200).IsRequired();

            entity.HasOne(e => e.Departure)
                .WithMany(d => d.Bookings)
                .HasForeignKey(e => e.DepartureId);
        });
    }
}

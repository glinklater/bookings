using Aspire.Npgsql;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Npgsql;

namespace Bookings;

public class BookingsDbContext(DbContextOptions<BookingsDbContext> options) : DbContext(options)
{
    public DbSet<Port> Ports => Set<Port>();
    public DbSet<Route> Routes => Set<Route>();
    public DbSet<RoutePort> RoutePorts => Set<RoutePort>();
    public DbSet<Trip> Trips => Set<Trip>();
    public DbSet<Departure> Departures => Set<Departure>();
    public DbSet<Booking> Bookings => Set<Booking>();

    public static DbContextOptionsBuilder<T> DefaultOptions<T>(
        DbContextOptionsBuilder<T> builder) where T : DbContext
    {
        return builder
            .EnableThreadSafetyChecks()
            .UseNpgsql(options => options
                .CommandTimeout(120)
                .SetPostgresVersion(new Version(18, 1))
            );
    }

    public static void ConfigureNpgsql(NpgsqlSettings settings)
    {
    }

    public static void ConfigureDataSource(NpgsqlDataSourceBuilder builder)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Port
        modelBuilder.Entity<Port>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnType("integer")
                .UseIdentityByDefaultColumn();
            entity.Property(e => e.Name).HasMaxLength(100).IsRequired();
        });

        // Route
        modelBuilder.Entity<Route>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnType("integer")
                .UseIdentityByDefaultColumn();
            entity.Property(e => e.Name).HasMaxLength(200).IsRequired();
        });

        // RoutePort (composite key)
        modelBuilder.Entity<RoutePort>(entity =>
        {
            entity.HasKey(e => new { e.RouteId, e.PortId });
            entity.Property(e => e.RouteId).HasColumnType("integer");
            entity.Property(e => e.PortId).HasColumnType("integer");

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
            entity.Property(e => e.Id).HasColumnType("bigint")
                .UseIdentityByDefaultColumn();
            entity.Property(e => e.RouteId).HasColumnType("integer");

            entity.HasOne(e => e.Route)
                .WithMany(r => r.Trips)
                .HasForeignKey(e => e.RouteId);
        });

        // DepartureTime
        modelBuilder.Entity<Departure>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).HasColumnType("bigint")
                .UseIdentityByDefaultColumn();
            entity.Property(e => e.TripId).HasColumnType("bigint");
            entity.Property(e => e.OriginPortId).HasColumnType("integer");
            entity.Property(e => e.DestinationPortId).HasColumnType("integer");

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
            entity.Property(e => e.DepartureId).HasColumnType("bigint");
            entity.Property(e => e.PassengerName).HasMaxLength(200).IsRequired();

            entity.HasOne(e => e.Departure)
                .WithMany(d => d.Bookings)
                .HasForeignKey(e => e.DepartureId);
        });
    }
}

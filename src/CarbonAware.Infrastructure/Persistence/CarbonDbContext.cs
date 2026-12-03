using CarbonAware.Domain;
using Microsoft.EntityFrameworkCore;

namespace CarbonAware.Infrastructure.Persistence;

/// <summary>EF Core model for forecast storage.</summary>
public class CarbonDbContext(DbContextOptions<CarbonDbContext> options) : DbContext(options)
{
    /// <summary>The 18 API regions (seeded by migration).</summary>
    public DbSet<Region> Regions => Set<Region>();

    /// <summary>Every regional forecast ever fetched.</summary>
    public DbSet<ForecastSnapshot> ForecastSnapshots => Set<ForecastSnapshot>();

    /// <summary>National forecast and actual per half hour.</summary>
    public DbSet<NationalActual> NationalActuals => Set<NationalActual>();

    /// <inheritdoc />
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Region>(e =>
        {
            e.Property(r => r.Id).ValueGeneratedNever();
            e.Property(r => r.ShortName).HasMaxLength(50).IsRequired();
            e.HasData(RegionSeed.All);
        });

        modelBuilder.Entity<ForecastSnapshot>(e =>
        {
            e.Property(s => s.IndexLabel).HasMaxLength(20).IsRequired();
            e.Property(s => s.FetchSlot).HasColumnType("datetimeoffset(0)");
            e.Property(s => s.FetchedAt).HasColumnType("datetimeoffset(0)");
            e.Property(s => s.PeriodStart).HasColumnType("datetimeoffset(0)");

            // The idempotency guard: the database itself refuses a second row for the same
            // region, period and fetch slot, even if two ingestion runs overlap.
            e.HasIndex(s => new { s.FetchSlot, s.RegionId, s.PeriodStart }).IsUnique();

            // Serves the accuracy queries, which look up all forecasts for one region and period.
            e.HasIndex(s => new { s.RegionId, s.PeriodStart });

            e.HasOne(s => s.Region).WithMany().HasForeignKey(s => s.RegionId);
        });

        modelBuilder.Entity<NationalActual>(e =>
        {
            e.HasKey(n => n.PeriodStart);
            e.Property(n => n.PeriodStart).HasColumnType("datetimeoffset(0)").ValueGeneratedNever();
        });
    }
}

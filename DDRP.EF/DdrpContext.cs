using Microsoft.EntityFrameworkCore;
using DDRP.EF.Model;
using DDRP.EF;

namespace DDRP.EF;

/// <summary>
/// Entity Framework context for DDRP entities.
/// </summary>
public class DdrpContext : DbContext
{
    /// <summary>
    /// Initializes a new instance of the DDRP context.
    /// </summary>
    /// <param name="options">EF configuration options.</param>
    public DdrpContext(DbContextOptions<DdrpContext> options)
        : base(options)
    {
    }

    /// <summary>
    /// Engine configuration set.
    /// </summary>
    public virtual DbSet<EngineConfiguration> EngineConfigurations { get; set; } = null!;

    /// <summary>
    /// DDRP configuration set.
    /// </summary>
    public virtual DbSet<DdrpConfiguration> DdrpConfigurations { get; set; } = null!;

    /// <summary>
    /// Climate suitability configuration set.
    /// </summary>
    public virtual DbSet<ClimateSuitabilityConfiguration> ClimateSuitabilityConfigurations { get; set; } = null!;

    /// <summary>
    /// Pest event set.
    /// </summary>
    public virtual DbSet<PestEvent> PestEvents { get; set; } = null!;

    /// <summary>
    /// Stage order set.
    /// </summary>
    public virtual DbSet<StageOrder> StageOrders { get; set; } = null!;

    /// <summary>
    /// Configures the EF relational model.
    /// </summary>
    /// <param name="modelBuilder">Model builder instance.</param>
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<EngineConfiguration>(entity =>
        {
            entity.ToTable("EngineConfiguration", "api");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.LatinName)
                .IsRequired()
                .HasMaxLength(255);
            entity.Property(e => e.SpeciesCode).HasMaxLength(40);
            entity.Property(e => e.ReferenceUrl).HasMaxLength(512);
            entity.HasIndex(e => e.SpeciesCode)
                .IsUnique()
                .HasFilter("[SpeciesCode] IS NOT NULL");
        });

        modelBuilder.Entity<DdrpConfiguration>(entity =>
        {
            entity.ToTable("DDRPConfiguration", "ddrp", table =>
                table.HasCheckConstraint(
                    "CK_DDRPConfiguration_CohortPercentage",
                    "[CohortPercentage] IS NULL OR ([CohortPercentage] > 0 AND [CohortPercentage] <= 1)"));
            entity.HasKey(e => e.Id);

            entity.Property(e => e.DDCalculationType).IsRequired();
            entity.Property(e => e.CohortPercentage).HasColumnType("float");
            entity.Property(e => e.OverwinteringStage)
                .HasConversion<string>()
                .HasMaxLength(50);
            entity.Property(e => e.StartDate)
                .HasMaxLength(5)
                .HasDefaultValue("01/01");
            entity.Property(e => e.Version).HasMaxLength(50);
            entity.Property(e => e.Status)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue(DdrpConfigurationStatus.Published);
            entity.Property(e => e.UpdatedBy).HasMaxLength(100);

            entity.HasOne(e => e.EngineConfiguration)
                .WithMany(ec => ec.DdrpConfigurations)
                .HasForeignKey(e => e.EngineConfigurationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.EngineConfigurationId);
            entity.HasIndex(e => new { e.EngineConfigurationId, e.Order });
        });

        modelBuilder.Entity<ClimateSuitabilityConfiguration>(entity =>
        {
            entity.ToTable("ClimateSuitabilityConfiguration", "ddrp");
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Version).HasMaxLength(50);

            entity.HasOne(e => e.EngineConfiguration)
                .WithMany(ec => ec.ClimateSuitabilityConfigurations)
                .HasForeignKey(e => e.EngineConfigurationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.EngineConfigurationId);
            entity.HasIndex(e => new { e.EngineConfigurationId, e.Order });
        });

        modelBuilder.Entity<PestEvent>(entity =>
        {
            entity.ToTable("PestEvent", "ddrp");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.StageName)
                .IsRequired()
                .HasConversion<string>()
                .HasMaxLength(50);
            entity.Property(e => e.StageEventFr).HasColumnType("nvarchar(max)");
            entity.Property(e => e.StageEventEn).HasColumnType("nvarchar(max)");
            entity.Property(e => e.CommentsFr).HasColumnType("nvarchar(max)");
            entity.Property(e => e.CommentsEn).HasColumnType("nvarchar(max)");

            entity.HasOne(e => e.DegreeDayConfiguration)
                .WithMany(d => d.PestEvents)
                .HasForeignKey(e => e.DegreeDayConfigurationId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.DegreeDayConfigurationId);
        });

        modelBuilder.Entity<StageOrder>(entity =>
        {
            entity.ToTable("StageOrder", "ddrp");
            entity.HasKey(e => e.Id);

            entity.Property(e => e.StageName)
                .IsRequired()
                .HasConversion<string>()
                .HasMaxLength(50);
            entity.Property(e => e.StageLabelFr).HasMaxLength(100);
            entity.Property(e => e.StageLabelEn).HasMaxLength(100);

            entity.HasOne(e => e.DegreeDayConfiguration)
                .WithMany(d => d.StageOrders)
                .HasForeignKey(e => e.DegreeDayConfigurationId)
                .OnDelete(DeleteBehavior.Cascade);

            // The unique composite index also covers the foreign key lookup.
            entity.HasIndex(e => new { e.DegreeDayConfigurationId, e.OrderIndex }).IsUnique();
        });
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using DDRP.EF;

#nullable disable

namespace DDRP.EF.Migrations
{
    [DbContext(typeof(DdrpContext))]
    [Migration("20260215160034_InitialDdrp")]
    partial class InitialDdrp
    {
        /// <inheritdoc />
        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "10.0.3")
                .HasAnnotation("Relational:MaxIdentifierLength", 128);

            SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

            modelBuilder.Entity("Ctifl.Pmfl.Ef.Models.Api.EngineConfiguration", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("LatinName")
                        .IsRequired()
                        .HasMaxLength(255)
                        .HasColumnType("nvarchar(255)");

                    b.Property<string>("ReferenceUrl")
                        .HasMaxLength(512)
                        .HasColumnType("nvarchar(512)");

                    b.Property<string>("SpeciesCode")
                        .HasMaxLength(40)
                        .HasColumnType("nvarchar(40)");

                    b.HasKey("Id");

                    b.HasIndex("SpeciesCode")
                        .IsUnique()
                        .HasFilter("[SpeciesCode] IS NOT NULL");

                    b.ToTable("EngineConfiguration", "api");
                });

            modelBuilder.Entity("Ctifl.Pmfl.Ef.Models.Ddrp.ClimateSuitabilityConfiguration", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<double>("ColdStressThreshold")
                        .HasColumnType("float");

                    b.Property<double>("ColdStressUnitsMax1")
                        .HasColumnType("float");

                    b.Property<double>("ColdStressUnitsMax2")
                        .HasColumnType("float");

                    b.Property<string>("Comments")
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("EngineConfigurationId")
                        .HasColumnType("int");

                    b.Property<bool?>("ExclusionsStressUnits")
                        .HasColumnType("bit");

                    b.Property<double>("HeatStressThreshold")
                        .HasColumnType("float");

                    b.Property<double>("HeatStressUnitsMax1")
                        .HasColumnType("float");

                    b.Property<double>("HeatStressUnitsMax2")
                        .HasColumnType("float");

                    b.Property<int?>("Order")
                        .HasColumnType("int");

                    b.Property<string>("Version")
                        .HasMaxLength(50)
                        .HasColumnType("nvarchar(50)");

                    b.HasKey("Id");

                    b.HasIndex("EngineConfigurationId");

                    b.ToTable("ClimateSuitabilityConfiguration", "ddrp");
                });

            modelBuilder.Entity("Ctifl.Pmfl.Ef.Models.Ddrp.DdrpConfiguration", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<double?>("AdultDD")
                        .HasColumnType("float");

                    b.Property<double?>("AdultOvipositionDD")
                        .HasColumnType("float");

                    b.Property<double?>("AdultOvipositionPeakDD")
                        .HasColumnType("float");

                    b.Property<double?>("AdultOvipositionPeakPercentage")
                        .HasColumnType("float");

                    b.Property<double?>("AdultPostOvipositionDD")
                        .HasColumnType("float");

                    b.Property<double?>("AdultPreOvipositionDD")
                        .HasColumnType("float");

                    b.Property<string>("Comments")
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("DDCalculationType")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<double?>("EggDD")
                        .HasColumnType("float");

                    b.Property<double?>("EmergenceDistributionLowerBound")
                        .HasColumnType("float");

                    b.Property<double?>("EmergenceDistributionMean")
                        .HasColumnType("float");

                    b.Property<string>("EmergenceDistributionShape")
                        .HasColumnType("nvarchar(max)");

                    b.Property<double?>("EmergenceDistributionUpperBound")
                        .HasColumnType("float");

                    b.Property<double?>("EmergenceDistributionVar")
                        .HasColumnType("float");

                    b.Property<int>("EngineConfigurationId")
                        .HasColumnType("int");

                    b.Property<double?>("LarvaeDD")
                        .HasColumnType("float");

                    b.Property<double?>("LarvaeL1DD")
                        .HasColumnType("float");

                    b.Property<double?>("LarvaeL2DD")
                        .HasColumnType("float");

                    b.Property<double?>("LarvaeL3DD")
                        .HasColumnType("float");

                    b.Property<double?>("LarvaeL4DD")
                        .HasColumnType("float");

                    b.Property<double?>("LarvaeL5DD")
                        .HasColumnType("float");

                    b.Property<double?>("LowerDevelopmentThreshold")
                        .HasColumnType("float");

                    b.Property<bool?>("ObligateDiapause")
                        .HasColumnType("bit");

                    b.Property<int?>("Order")
                        .HasColumnType("int");

                    b.Property<double?>("OverwinteringAdultDD")
                        .HasColumnType("float");

                    b.Property<double?>("OverwinteringEggDD")
                        .HasColumnType("float");

                    b.Property<double?>("OverwinteringLarvaeDD")
                        .HasColumnType("float");

                    b.Property<double?>("OverwinteringPupaeDD")
                        .HasColumnType("float");

                    b.Property<string>("OverwinteringStage")
                        .HasMaxLength(50)
                        .HasColumnType("nvarchar(50)");

                    b.Property<int?>("PemNumGens")
                        .HasColumnType("int");

                    b.Property<double?>("PhotoperiodBiofixHours")
                        .HasColumnType("float");

                    b.Property<double?>("PupaeDD")
                        .HasColumnType("float");

                    b.Property<string>("StartDate")
                        .IsRequired()
                        .ValueGeneratedOnAdd()
                        .HasMaxLength(5)
                        .HasColumnType("nvarchar(5)")
                        .HasDefaultValue("01/01");

                    b.Property<double?>("UpperDevelopmentThreshold")
                        .HasColumnType("float");

                    b.Property<string>("Version")
                        .HasMaxLength(50)
                        .HasColumnType("nvarchar(50)");

                    b.HasKey("Id");

                    b.HasIndex("EngineConfigurationId");

                    b.ToTable("DDRPConfiguration", "ddrp");
                });

            modelBuilder.Entity("Ctifl.Pmfl.Ef.Models.Ddrp.PestEvent", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("CommentsKey")
                        .HasMaxLength(256)
                        .HasColumnType("nvarchar(256)");

                    b.Property<int>("DegreeDayConfigurationId")
                        .HasColumnType("int");

                    b.Property<bool?>("IsOverwinterEvent")
                        .HasColumnType("bit");

                    b.Property<double>("StageEventDD")
                        .HasColumnType("float");

                    b.Property<string>("StageEventLabelKey")
                        .HasMaxLength(256)
                        .HasColumnType("nvarchar(256)");

                    b.Property<string>("StageName")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("nvarchar(50)");

                    b.HasKey("Id");

                    b.HasIndex("DegreeDayConfigurationId");

                    b.ToTable("PestEvent", "ddrp");
                });

            modelBuilder.Entity("Ctifl.Pmfl.Ef.Models.Ddrp.StageOrder", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<int>("DegreeDayConfigurationId")
                        .HasColumnType("int");

                    b.Property<int>("OrderIndex")
                        .HasColumnType("int");

                    b.Property<string>("StageName")
                        .IsRequired()
                        .HasMaxLength(50)
                        .HasColumnType("nvarchar(50)");

                    b.HasKey("Id");

                    b.HasIndex("DegreeDayConfigurationId");

                    b.HasIndex("DegreeDayConfigurationId", "OrderIndex")
                        .IsUnique();

                    b.ToTable("StageOrder", "ddrp");
                });

            modelBuilder.Entity("Ctifl.Pmfl.Ef.Models.Ddrp.ClimateSuitabilityConfiguration", b =>
                {
                    b.HasOne("Ctifl.Pmfl.Ef.Models.Api.EngineConfiguration", "EngineConfiguration")
                        .WithMany("ClimateSuitabilityConfigurations")
                        .HasForeignKey("EngineConfigurationId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("EngineConfiguration");
                });

            modelBuilder.Entity("Ctifl.Pmfl.Ef.Models.Ddrp.DdrpConfiguration", b =>
                {
                    b.HasOne("Ctifl.Pmfl.Ef.Models.Api.EngineConfiguration", "EngineConfiguration")
                        .WithMany("DdrpConfigurations")
                        .HasForeignKey("EngineConfigurationId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("EngineConfiguration");
                });

            modelBuilder.Entity("Ctifl.Pmfl.Ef.Models.Ddrp.PestEvent", b =>
                {
                    b.HasOne("Ctifl.Pmfl.Ef.Models.Ddrp.DdrpConfiguration", "DegreeDayConfiguration")
                        .WithMany("PestEvents")
                        .HasForeignKey("DegreeDayConfigurationId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("DegreeDayConfiguration");
                });

            modelBuilder.Entity("Ctifl.Pmfl.Ef.Models.Ddrp.StageOrder", b =>
                {
                    b.HasOne("Ctifl.Pmfl.Ef.Models.Ddrp.DdrpConfiguration", "DegreeDayConfiguration")
                        .WithMany("StageOrders")
                        .HasForeignKey("DegreeDayConfigurationId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("DegreeDayConfiguration");
                });

            modelBuilder.Entity("Ctifl.Pmfl.Ef.Models.Api.EngineConfiguration", b =>
                {
                    b.Navigation("ClimateSuitabilityConfigurations");

                    b.Navigation("DdrpConfigurations");
                });

            modelBuilder.Entity("Ctifl.Pmfl.Ef.Models.Ddrp.DdrpConfiguration", b =>
                {
                    b.Navigation("PestEvents");

                    b.Navigation("StageOrders");
                });
#pragma warning restore 612, 618
        }
    }
}

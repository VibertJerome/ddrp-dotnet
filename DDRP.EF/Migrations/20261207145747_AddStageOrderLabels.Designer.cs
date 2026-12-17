using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using DDRP.EF;

#nullable disable

namespace DDRP.EF.Migrations;

[DbContext(typeof(DdrpContext))]
[Migration("20261207145747_AddStageOrderLabels")]
partial class _20261207145747_AddStageOrderLabels
{
    /// <inheritdoc />
    protected override void BuildTargetModel(ModelBuilder modelBuilder)
    {
#pragma warning disable 612, 618
        modelBuilder
            .HasAnnotation("ProductVersion", "11.0.0")
            .HasAnnotation("Relational:MaxIdentifierLength", 128);

        SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

        modelBuilder.Entity("Ddrp_Dotnet.EF.Model.ClimateSuitabilityConfiguration", b =>
            {
                var id = b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("int");

                SqlServerPropertyBuilderExtensions.UseIdentityColumn(id);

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

                b.HasIndex("EngineConfigurationId", "Order");

                b.ToTable("ClimateSuitabilityConfiguration", "ddrp");
            });

        modelBuilder.Entity("Ddrp_Dotnet.EF.Model.DdrpConfiguration", b =>
            {
                var id = b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("int");

                SqlServerPropertyBuilderExtensions.UseIdentityColumn(id);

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

                b.Property<double?>("CohortPercentage")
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

                b.HasIndex("EngineConfigurationId", "Order");

                b.ToTable("DDRPConfiguration", "ddrp", t =>
                    {
                        t.HasCheckConstraint("CK_DDRPConfiguration_CohortPercentage", "[CohortPercentage] IS NULL OR ([CohortPercentage] > 0 AND [CohortPercentage] <= 1)");
                    });
            });

        modelBuilder.Entity("Ddrp_Dotnet.EF.Model.EngineConfiguration", b =>
            {
                var id = b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("int");

                SqlServerPropertyBuilderExtensions.UseIdentityColumn(id);

                b.Property<string>("EnglishName")
                    .HasColumnType("nvarchar(max)");

                b.Property<bool>("Forecast")
                    .HasColumnType("bit");

                b.Property<string>("FrenchName")
                    .HasColumnType("nvarchar(max)");

                b.Property<string>("LatinName")
                    .IsRequired()
                    .HasMaxLength(255)
                    .HasColumnType("nvarchar(255)");

                b.Property<string>("MarkdownInformationEn")
                    .HasColumnType("nvarchar(max)");

                b.Property<string>("MarkdownInformationFr")
                    .HasColumnType("nvarchar(max)");

                b.Property<int>("MaxAllowedWeatherDays")
                    .HasColumnType("int");

                b.Property<int?>("ModelId")
                    .HasColumnType("int");

                b.Property<string>("ReferenceUrl")
                    .HasMaxLength(512)
                    .HasColumnType("nvarchar(512)");

                b.Property<string>("SpeciesCode")
                    .HasMaxLength(40)
                    .HasColumnType("nvarchar(40)");

                b.Property<int?>("TaxonomyId")
                    .HasColumnType("int");

                b.HasKey("Id");

                b.HasIndex("SpeciesCode")
                    .IsUnique()
                    .HasFilter("[SpeciesCode] IS NOT NULL");

                b.ToTable("EngineConfiguration", "api");
            });

        modelBuilder.Entity("Ddrp_Dotnet.EF.Model.PestEvent", b =>
            {
                var id = b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("int");

                SqlServerPropertyBuilderExtensions.UseIdentityColumn(id);

                b.Property<string>("CommentsEn")
                    .HasColumnType("nvarchar(max)");

                b.Property<string>("CommentsFr")
                    .HasColumnType("nvarchar(max)");

                b.Property<int>("DegreeDayConfigurationId")
                    .HasColumnType("int");

                b.Property<bool?>("IsOverwinterEvent")
                    .HasColumnType("bit");

                b.Property<double>("StageEventDD")
                    .HasColumnType("float");

                b.Property<string>("StageEventEn")
                    .HasColumnType("nvarchar(max)");

                b.Property<string>("StageEventFr")
                    .HasColumnType("nvarchar(max)");

                b.Property<string>("StageName")
                    .IsRequired()
                    .HasMaxLength(50)
                    .HasColumnType("nvarchar(50)");

                b.HasKey("Id");

                b.HasIndex("DegreeDayConfigurationId");

                b.ToTable("PestEvent", "ddrp");
            });

        modelBuilder.Entity("Ddrp_Dotnet.EF.Model.StageOrder", b =>
            {
                var id = b.Property<int>("Id")
                    .ValueGeneratedOnAdd()
                    .HasColumnType("int");

                SqlServerPropertyBuilderExtensions.UseIdentityColumn(id);

                b.Property<int>("DegreeDayConfigurationId")
                    .HasColumnType("int");

                b.Property<int>("OrderIndex")
                    .HasColumnType("int");

                b.Property<string>("StageLabelEn")
                    .HasMaxLength(100)
                    .HasColumnType("nvarchar(100)");

                b.Property<string>("StageLabelFr")
                    .HasMaxLength(100)
                    .HasColumnType("nvarchar(100)");

                b.Property<string>("StageName")
                    .IsRequired()
                    .HasMaxLength(50)
                    .HasColumnType("nvarchar(50)");

                b.HasKey("Id");

                b.HasIndex("DegreeDayConfigurationId", "OrderIndex")
                    .IsUnique();

                b.ToTable("StageOrder", "ddrp");
            });

        modelBuilder.Entity("Ddrp_Dotnet.EF.Model.ClimateSuitabilityConfiguration", b =>
            {
                b.HasOne("Ddrp_Dotnet.EF.Model.EngineConfiguration", "EngineConfiguration")
                    .WithMany("ClimateSuitabilityConfigurations")
                    .HasForeignKey("EngineConfigurationId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();

                b.Navigation("EngineConfiguration");
            });

        modelBuilder.Entity("Ddrp_Dotnet.EF.Model.DdrpConfiguration", b =>
            {
                b.HasOne("Ddrp_Dotnet.EF.Model.EngineConfiguration", "EngineConfiguration")
                    .WithMany("DdrpConfigurations")
                    .HasForeignKey("EngineConfigurationId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();

                b.Navigation("EngineConfiguration");
            });

        modelBuilder.Entity("Ddrp_Dotnet.EF.Model.PestEvent", b =>
            {
                b.HasOne("Ddrp_Dotnet.EF.Model.DdrpConfiguration", "DegreeDayConfiguration")
                    .WithMany("PestEvents")
                    .HasForeignKey("DegreeDayConfigurationId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();

                b.Navigation("DegreeDayConfiguration");
            });

        modelBuilder.Entity("Ddrp_Dotnet.EF.Model.StageOrder", b =>
            {
                b.HasOne("Ddrp_Dotnet.EF.Model.DdrpConfiguration", "DegreeDayConfiguration")
                    .WithMany("StageOrders")
                    .HasForeignKey("DegreeDayConfigurationId")
                    .OnDelete(DeleteBehavior.Cascade)
                    .IsRequired();

                b.Navigation("DegreeDayConfiguration");
            });

        modelBuilder.Entity("Ddrp_Dotnet.EF.Model.DdrpConfiguration", b =>
            {
                b.Navigation("PestEvents");

                b.Navigation("StageOrders");
            });

        modelBuilder.Entity("Ddrp_Dotnet.EF.Model.EngineConfiguration", b =>
            {
                b.Navigation("ClimateSuitabilityConfigurations");

                b.Navigation("DdrpConfigurations");
            });
#pragma warning restore 612, 618
    }
}

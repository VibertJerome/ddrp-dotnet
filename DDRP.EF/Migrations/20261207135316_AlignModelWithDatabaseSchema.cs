using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DDRP.EF.Migrations;

/// <summary>
/// Aligns the EF model snapshot with the schema that the databases already have. The tables were created outside
/// EF migrations, so the snapshot had drifted: seven <c>api.EngineConfiguration</c> columns were unknown to the
/// model, <c>ModelId</c> is nullable, and the index sets differed. Every statement is guarded, so the migration is
/// a no-op for objects that already exist; on the known databases it only creates the unique
/// <c>SpeciesCode</c> index, which the model declared but no database had.
/// </summary>
public partial class _20261207135316_AlignModelWithDatabaseSchema : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Columns that exist in the databases but were missing from the model.
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'api.EngineConfiguration', N'FrenchName') IS NULL
                ALTER TABLE [api].[EngineConfiguration] ADD [FrenchName] nvarchar(max) NULL;

            IF COL_LENGTH(N'api.EngineConfiguration', N'EnglishName') IS NULL
                ALTER TABLE [api].[EngineConfiguration] ADD [EnglishName] nvarchar(max) NULL;

            IF COL_LENGTH(N'api.EngineConfiguration', N'TaxonomyId') IS NULL
                ALTER TABLE [api].[EngineConfiguration] ADD [TaxonomyId] int NULL;

            IF COL_LENGTH(N'api.EngineConfiguration', N'Forecast') IS NULL
                ALTER TABLE [api].[EngineConfiguration]
                    ADD [Forecast] bit NOT NULL CONSTRAINT [DF_EngineConfiguration_Forecast] DEFAULT (0);

            IF COL_LENGTH(N'api.EngineConfiguration', N'MaxAllowedWeatherDays') IS NULL
                ALTER TABLE [api].[EngineConfiguration]
                    ADD [MaxAllowedWeatherDays] int NOT NULL
                        CONSTRAINT [DF_EngineConfiguration_MaxAllowedWeatherDays] DEFAULT (0);

            IF COL_LENGTH(N'api.EngineConfiguration', N'MarkdownInformationFr') IS NULL
                ALTER TABLE [api].[EngineConfiguration] ADD [MarkdownInformationFr] nvarchar(max) NULL;

            IF COL_LENGTH(N'api.EngineConfiguration', N'MarkdownInformationEn') IS NULL
                ALTER TABLE [api].[EngineConfiguration] ADD [MarkdownInformationEn] nvarchar(max) NULL;
            """);

        // ModelId is nullable in the databases; the model now says so too.
        migrationBuilder.Sql("""
            IF EXISTS (
                SELECT 1 FROM sys.columns
                WHERE [object_id] = OBJECT_ID(N'api.EngineConfiguration') AND [name] = N'ModelId' AND [is_nullable] = 0
            )
                ALTER TABLE [api].[EngineConfiguration] ALTER COLUMN [ModelId] int NULL;
            """);

        // Index sets: the composite (EngineConfigurationId, Order) indexes exist in the databases; the single-column
        // StageOrder index does not (the unique composite index covers it); the unique SpeciesCode index was
        // declared by the model but never created.
        migrationBuilder.Sql("""
            DROP INDEX IF EXISTS [IX_StageOrder_DegreeDayConfigurationId] ON [ddrp].[StageOrder];

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE [object_id] = OBJECT_ID(N'ddrp.DDRPConfiguration')
                  AND [name] = N'IX_DDRPConfiguration_EngineConfigurationId_Order'
            )
                CREATE INDEX [IX_DDRPConfiguration_EngineConfigurationId_Order]
                    ON [ddrp].[DDRPConfiguration] ([EngineConfigurationId], [Order]);

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE [object_id] = OBJECT_ID(N'ddrp.ClimateSuitabilityConfiguration')
                  AND [name] = N'IX_ClimateSuitabilityConfiguration_EngineConfigurationId_Order'
            )
                CREATE INDEX [IX_ClimateSuitabilityConfiguration_EngineConfigurationId_Order]
                    ON [ddrp].[ClimateSuitabilityConfiguration] ([EngineConfigurationId], [Order]);

            IF NOT EXISTS (
                SELECT 1 FROM sys.indexes
                WHERE [object_id] = OBJECT_ID(N'api.EngineConfiguration')
                  AND [name] = N'IX_EngineConfiguration_SpeciesCode'
            )
                CREATE UNIQUE INDEX [IX_EngineConfiguration_SpeciesCode]
                    ON [api].[EngineConfiguration] ([SpeciesCode])
                    WHERE [SpeciesCode] IS NOT NULL;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Only the index that Up creates on the known databases is reverted. The columns and the other indexes
        // existed before this migration and hold data used outside this project, so they are deliberately kept.
        migrationBuilder.Sql("""
            DROP INDEX IF EXISTS [IX_EngineConfiguration_SpeciesCode] ON [api].[EngineConfiguration];
            """);
    }
}

using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Assigns the public PMFL model identifier 40 to Pseudaulacaspis pentagona (engine configuration 63, DDRP
/// configuration 27). Its <c>ModelId</c> was 0, the default value shared by the configurations that are not published:
/// the API never resolves 0 to a model (<c>WebAPI/PublicModelId.cs</c>), so the model could not be exposed.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261208100000_SetPseudaulacaspisPublicModelId")]
public sealed class SetPseudaulacaspisPublicModelId : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF NOT EXISTS (
                SELECT 1 FROM [api].[EngineConfiguration] AS e
                WHERE e.[Id] = 63 AND e.[ModelId] IN (0, 40)
                  AND EXISTS (SELECT 1 FROM [ddrp].[DDRPConfiguration] AS d WHERE d.[Id] = 27 AND d.[EngineConfigurationId] = 63)
            )
                THROW 51276, 'Engine configuration 63 changed; review it before assigning its public model id.', 1;

            IF EXISTS (SELECT 1 FROM [api].[EngineConfiguration] WHERE [ModelId] = 40 AND [Id] <> 63)
                THROW 51277, 'Public model id 40 is already used by another engine configuration.', 1;

            UPDATE [api].[EngineConfiguration] SET [ModelId] = 40 WHERE [Id] = 63;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [api].[EngineConfiguration] SET [ModelId] = 0 WHERE [Id] = 63 AND [ModelId] = 40;
            """);
    }
}

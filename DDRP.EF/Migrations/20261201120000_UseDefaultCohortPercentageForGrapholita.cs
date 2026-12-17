using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Lets the Grapholita molesta configuration use the engine default cohort percentage (R ddrp_v3 value)
/// like every other bounded configuration, instead of its explicit 100%.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261201120000_UseDefaultCohortPercentageForGrapholita")]
public sealed class UseDefaultCohortPercentageForGrapholita : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[DDRPConfiguration]
            SET [CohortPercentage] = NULL
            WHERE [Id] = 34 AND [CohortPercentage] = 1
              AND [EmergenceDistributionShape] = N'lognormal'
              AND [EmergenceDistributionLowerBound] = 1 AND [EmergenceDistributionUpperBound] = 1000;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            UPDATE [ddrp].[DDRPConfiguration]
            SET [CohortPercentage] = 1
            WHERE [Id] = 34 AND [CohortPercentage] IS NULL
              AND [EmergenceDistributionShape] = N'lognormal'
              AND [EmergenceDistributionLowerBound] = 1 AND [EmergenceDistributionUpperBound] = 1000;
            """);
    }
}

using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DDRP.EF;

namespace DDRP.EF.Migrations;

/// <summary>
/// Adds an optional per-configuration population percentage for cohort simulations.
/// The statements are guarded: some databases received the column and its constraint outside EF migrations and
/// have no migration history, so the migration must also succeed when both already exist.
/// </summary>
[DbContext(typeof(DdrpContext))]
[Migration("20261120170000_AddDdrpCohortPercentage")]
public sealed class AddDdrpCohortPercentage : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Two batches: the constraint cannot be compiled in the batch that adds the column it references.
        migrationBuilder.Sql("""
            IF COL_LENGTH(N'ddrp.DDRPConfiguration', N'CohortPercentage') IS NULL
                ALTER TABLE [ddrp].[DDRPConfiguration] ADD [CohortPercentage] float NULL;
            """);

        migrationBuilder.Sql("""
            IF NOT EXISTS (
                SELECT 1 FROM sys.check_constraints
                WHERE [parent_object_id] = OBJECT_ID(N'ddrp.DDRPConfiguration')
                  AND [name] = N'CK_DDRPConfiguration_CohortPercentage'
            )
                ALTER TABLE [ddrp].[DDRPConfiguration]
                    ADD CONSTRAINT [CK_DDRPConfiguration_CohortPercentage]
                    CHECK ([CohortPercentage] IS NULL OR ([CohortPercentage] > 0 AND [CohortPercentage] <= 1));
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropCheckConstraint(
            name: "CK_DDRPConfiguration_CohortPercentage",
            schema: "ddrp",
            table: "DDRPConfiguration");

        migrationBuilder.DropColumn(
            name: "CohortPercentage",
            schema: "ddrp",
            table: "DDRPConfiguration");
    }
}

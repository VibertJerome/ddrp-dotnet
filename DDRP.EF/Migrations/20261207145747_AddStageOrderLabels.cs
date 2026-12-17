using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DDRP.EF.Migrations;

/// <summary>
/// Adds optional species-specific display labels to <c>ddrp.StageOrder</c> (<c>StageLabelFr</c>, <c>StageLabelEn</c>).
/// When set, the engine reports them instead of its default stage names; the stage keys are unchanged.
/// </summary>
public partial class _20261207145747_AddStageOrderLabels : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "StageLabelEn",
            schema: "ddrp",
            table: "StageOrder",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "StageLabelFr",
            schema: "ddrp",
            table: "StageOrder",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "StageLabelEn",
            schema: "ddrp",
            table: "StageOrder");

        migrationBuilder.DropColumn(
            name: "StageLabelFr",
            schema: "ddrp",
            table: "StageOrder");
    }
}

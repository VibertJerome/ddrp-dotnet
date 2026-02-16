using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ddrp_Dotnet.Ef.Migrations
{
    /// <inheritdoc />
    public partial class InitialDdrp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "OverwinteringStage",
                schema: "ddrp",
                table: "DDRPConfiguration",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "OverwinteringStage",
                schema: "ddrp",
                table: "DDRPConfiguration",
                type: "int",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(50)",
                oldMaxLength: 50,
                oldNullable: true);
        }
    }
}

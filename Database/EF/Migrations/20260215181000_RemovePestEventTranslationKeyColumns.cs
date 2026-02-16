using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Ddrp_Dotnet.Ef.Migrations
{
    /// <inheritdoc />
    public partial class RemovePestEventTranslationKeyColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CommentsKey",
                schema: "ddrp",
                table: "PestEvent");

            migrationBuilder.DropColumn(
                name: "StageEventLabelKey",
                schema: "ddrp",
                table: "PestEvent");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CommentsKey",
                schema: "ddrp",
                table: "PestEvent",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "StageEventLabelKey",
                schema: "ddrp",
                table: "PestEvent",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);
        }
    }
}

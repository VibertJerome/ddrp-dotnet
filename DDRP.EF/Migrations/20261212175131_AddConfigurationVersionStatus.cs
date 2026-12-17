using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DDRP.EF.Migrations;

/// <summary>
/// Adds version lifecycle columns to <c>ddrp.DDRPConfiguration</c>: <c>Status</c> (existing rows become
/// <c>Published</c>), <c>BasedOnConfigurationId</c>, <c>Changelog</c>, <c>UpdatedOn</c> and <c>UpdatedBy</c>. Drafts never
/// run; publishing a draft makes it the configuration the simulation routes run.
/// </summary>
public partial class AddConfigurationVersionStatus : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "BasedOnConfigurationId",
            schema: "ddrp",
            table: "DDRPConfiguration",
            type: "int",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Changelog",
            schema: "ddrp",
            table: "DDRPConfiguration",
            type: "nvarchar(max)",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "Status",
            schema: "ddrp",
            table: "DDRPConfiguration",
            type: "nvarchar(20)",
            maxLength: 20,
            nullable: false,
            defaultValue: "Published");

        migrationBuilder.AddColumn<string>(
            name: "UpdatedBy",
            schema: "ddrp",
            table: "DDRPConfiguration",
            type: "nvarchar(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "UpdatedOn",
            schema: "ddrp",
            table: "DDRPConfiguration",
            type: "datetime2",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "BasedOnConfigurationId",
            schema: "ddrp",
            table: "DDRPConfiguration");

        migrationBuilder.DropColumn(
            name: "Changelog",
            schema: "ddrp",
            table: "DDRPConfiguration");

        migrationBuilder.DropColumn(
            name: "Status",
            schema: "ddrp",
            table: "DDRPConfiguration");

        migrationBuilder.DropColumn(
            name: "UpdatedBy",
            schema: "ddrp",
            table: "DDRPConfiguration");

        migrationBuilder.DropColumn(
            name: "UpdatedOn",
            schema: "ddrp",
            table: "DDRPConfiguration");
    }
}

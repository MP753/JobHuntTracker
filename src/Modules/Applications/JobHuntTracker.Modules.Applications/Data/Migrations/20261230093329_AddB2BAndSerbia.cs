using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobHuntTracker.Modules.Applications.Data.Migrations;

/// <inheritdoc />
public partial class AddB2BAndSerbia : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "is_b2b",
            schema: "applications",
            table: "applications",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<bool>(
            name: "is_in_serbia",
            schema: "applications",
            table: "applications",
            type: "boolean",
            nullable: false,
            defaultValue: false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "is_b2b",
            schema: "applications",
            table: "applications");

        migrationBuilder.DropColumn(
            name: "is_in_serbia",
            schema: "applications",
            table: "applications");
    }
}

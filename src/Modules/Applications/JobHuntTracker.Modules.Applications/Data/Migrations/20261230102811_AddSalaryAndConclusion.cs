using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobHuntTracker.Modules.Applications.Data.Migrations;

/// <inheritdoc />
public partial class AddSalaryAndConclusion : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "conclusion",
            schema: "applications",
            table: "applications",
            type: "character varying(5000)",
            maxLength: 5000,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "expected_salary",
            schema: "applications",
            table: "applications",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "salary_range",
            schema: "applications",
            table: "applications",
            type: "character varying(100)",
            maxLength: 100,
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "conclusion",
            schema: "applications",
            table: "applications");

        migrationBuilder.DropColumn(
            name: "expected_salary",
            schema: "applications",
            table: "applications");

        migrationBuilder.DropColumn(
            name: "salary_range",
            schema: "applications",
            table: "applications");
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace JobHuntTracker.Modules.Applications.Data.Migrations;

/// <inheritdoc />
public partial class CreateApplications : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "applications");

        migrationBuilder.CreateTable(
            name: "applications",
            schema: "applications",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                company = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                position = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                job_description = table.Column<string>(type: "character varying(20000)", maxLength: 20000, nullable: false),
                status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_applications", x => x.id);
            });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "applications",
            schema: "applications");
    }
}

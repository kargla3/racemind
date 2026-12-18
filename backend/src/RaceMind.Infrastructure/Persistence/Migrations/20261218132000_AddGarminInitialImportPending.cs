using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RaceMind.Infrastructure.Persistence.Migrations;

public partial class AddGarminInitialImportPending : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<bool>(
            name: "GarminInitialImportPending",
            table: "AspNetUsers",
            type: "boolean",
            nullable: true);

        migrationBuilder.Sql("""
            UPDATE "AspNetUsers" AS users
            SET "GarminInitialImportPending" = TRUE
            FROM garmin_credentials AS credentials
            WHERE users."Id" = credentials."UserId";
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "GarminInitialImportPending",
            table: "AspNetUsers");
    }
}

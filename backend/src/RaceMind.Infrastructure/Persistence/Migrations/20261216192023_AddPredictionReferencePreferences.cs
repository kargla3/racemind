using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RaceMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddPredictionReferencePreferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "activity_prediction_preferences",
                columns: table => new
                {
                    ActivityId = table.Column<Guid>(name: "activity_id", type: "uuid", nullable: false),
                    ReferenceUsage = table.Column<string>(name: "reference_usage", type: "character varying(20)", maxLength: 20, nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(name: "updated_at", type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_activity_prediction_preferences", x => x.ActivityId);
                    table.ForeignKey(
                        name: "FK_activity_prediction_preferences_activities_ActivityId",
                        column: x => x.ActivityId,
                        principalTable: "activities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "activity_prediction_preferences");
        }
    }
}


using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CaseTrace.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class UniquePlacements : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Placements_SuspectId",
                table: "Placements");

            migrationBuilder.CreateIndex(
                name: "IX_Placements_SuspectId_LocationId_StartUtc_EndUtc_Source_Evid~",
                table: "Placements",
                columns: new[] { "SuspectId", "LocationId", "StartUtc", "EndUtc", "Source", "EvidenceId" },
                unique: true)
                .Annotation("Npgsql:NullsDistinct", false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Placements_SuspectId_LocationId_StartUtc_EndUtc_Source_Evid~",
                table: "Placements");

            migrationBuilder.CreateIndex(
                name: "IX_Placements_SuspectId",
                table: "Placements",
                column: "SuspectId");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusFix.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M8Notifications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InAppNotifications",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                    RecipientId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Message = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ReadAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    FaultReportId = table.Column<long>(type: "bigint", nullable: true),
                    MaintenanceIssueId = table.Column<long>(type: "bigint", nullable: true)
                },
                constraints: table => table.PrimaryKey("PK_InAppNotifications", x => x.Id));

            migrationBuilder.AddForeignKey(
                name: "FK_InAppNotifications_AspNetUsers_RecipientId",
                table: "InAppNotifications",
                column: "RecipientId",
                principalTable: "AspNetUsers",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.CreateIndex("IX_InAppNotifications_FaultReportId", "InAppNotifications", "FaultReportId");
            migrationBuilder.CreateIndex("IX_InAppNotifications_MaintenanceIssueId", "InAppNotifications", "MaintenanceIssueId");
            migrationBuilder.CreateIndex("IX_InAppNotifications_RecipientId_ReadAtUtc_CreatedAtUtc", "InAppNotifications", new[] { "RecipientId", "ReadAtUtc", "CreatedAtUtc" });

            migrationBuilder.AddForeignKey(
                name: "FK_InAppNotifications_FaultReports_FaultReportId",
                table: "InAppNotifications",
                column: "FaultReportId",
                principalTable: "FaultReports",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_InAppNotifications_MaintenanceIssues_MaintenanceIssueId",
                table: "InAppNotifications",
                column: "MaintenanceIssueId",
                principalTable: "MaintenanceIssues",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InAppNotifications_AspNetUsers_RecipientId",
                table: "InAppNotifications");

            migrationBuilder.DropForeignKey(
                name: "FK_InAppNotifications_FaultReports_FaultReportId",
                table: "InAppNotifications");

            migrationBuilder.DropForeignKey(
                name: "FK_InAppNotifications_MaintenanceIssues_MaintenanceIssueId",
                table: "InAppNotifications");

            migrationBuilder.DropTable("InAppNotifications");
        }
    }
}

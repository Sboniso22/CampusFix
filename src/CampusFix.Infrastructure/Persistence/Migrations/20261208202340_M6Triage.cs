using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CampusFix.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class M6Triage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ConcurrencyToken",
                table: "FaultReports",
                type: "uniqueidentifier",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "MaintenanceIssues",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Reference = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    PriorityCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CurrentAssigneeId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    AssignedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    AssignedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ConcurrencyToken = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceIssues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaintenanceIssues_AspNetUsers_AssignedByUserId",
                        column: x => x.AssignedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaintenanceIssues_AspNetUsers_CreatedByUserId",
                        column: x => x.CreatedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaintenanceIssues_AspNetUsers_CurrentAssigneeId",
                        column: x => x.CurrentAssigneeId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "TriageReviews",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FaultReportId = table.Column<long>(type: "bigint", nullable: false),
                    Outcome = table.Column<int>(type: "int", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ReviewerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ReviewedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TriageReviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TriageReviews_AspNetUsers_ReviewerId",
                        column: x => x.ReviewerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_TriageReviews_FaultReports_FaultReportId",
                        column: x => x.FaultReportId,
                        principalTable: "FaultReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UnrelatedReportDecisions",
                columns: table => new
                {
                    ReportIdLow = table.Column<long>(type: "bigint", nullable: false),
                    ReportIdHigh = table.Column<long>(type: "bigint", nullable: false),
                    ReviewerId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    DecidedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UnrelatedReportDecisions", x => new { x.ReportIdLow, x.ReportIdHigh });
                    table.ForeignKey(
                        name: "FK_UnrelatedReportDecisions_AspNetUsers_ReviewerId",
                        column: x => x.ReviewerId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UnrelatedReportDecisions_FaultReports_ReportIdHigh",
                        column: x => x.ReportIdHigh,
                        principalTable: "FaultReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UnrelatedReportDecisions_FaultReports_ReportIdLow",
                        column: x => x.ReportIdLow,
                        principalTable: "FaultReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IssueAssignmentHistory",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaintenanceIssueId = table.Column<long>(type: "bigint", nullable: false),
                    PreviousTechnicianId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    NewTechnicianId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AssignedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    AssignedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IssueAssignmentHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IssueAssignmentHistory_AspNetUsers_AssignedByUserId",
                        column: x => x.AssignedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IssueAssignmentHistory_AspNetUsers_NewTechnicianId",
                        column: x => x.NewTechnicianId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IssueAssignmentHistory_AspNetUsers_PreviousTechnicianId",
                        column: x => x.PreviousTechnicianId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IssueAssignmentHistory_MaintenanceIssues_MaintenanceIssueId",
                        column: x => x.MaintenanceIssueId,
                        principalTable: "MaintenanceIssues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "IssuePriorityHistory",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaintenanceIssueId = table.Column<long>(type: "bigint", nullable: false),
                    PreviousPriorityCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    NewPriorityCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    ChangedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    ChangedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IssuePriorityHistory", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IssuePriorityHistory_AspNetUsers_ChangedByUserId",
                        column: x => x.ChangedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_IssuePriorityHistory_MaintenanceIssues_MaintenanceIssueId",
                        column: x => x.MaintenanceIssueId,
                        principalTable: "MaintenanceIssues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MaintenanceIssueReportLinks",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MaintenanceIssueId = table.Column<long>(type: "bigint", nullable: false),
                    FaultReportId = table.Column<long>(type: "bigint", nullable: false),
                    LinkedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    LinkedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceIssueReportLinks", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaintenanceIssueReportLinks_AspNetUsers_LinkedByUserId",
                        column: x => x.LinkedByUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaintenanceIssueReportLinks_FaultReports_FaultReportId",
                        column: x => x.FaultReportId,
                        principalTable: "FaultReports",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaintenanceIssueReportLinks_MaintenanceIssues_MaintenanceIssueId",
                        column: x => x.MaintenanceIssueId,
                        principalTable: "MaintenanceIssues",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_IssueAssignmentHistory_AssignedByUserId",
                table: "IssueAssignmentHistory",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_IssueAssignmentHistory_MaintenanceIssueId_AssignedAtUtc",
                table: "IssueAssignmentHistory",
                columns: new[] { "MaintenanceIssueId", "AssignedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_IssueAssignmentHistory_NewTechnicianId",
                table: "IssueAssignmentHistory",
                column: "NewTechnicianId");

            migrationBuilder.CreateIndex(
                name: "IX_IssueAssignmentHistory_PreviousTechnicianId",
                table: "IssueAssignmentHistory",
                column: "PreviousTechnicianId");

            migrationBuilder.CreateIndex(
                name: "IX_IssuePriorityHistory_ChangedByUserId",
                table: "IssuePriorityHistory",
                column: "ChangedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_IssuePriorityHistory_MaintenanceIssueId_ChangedAtUtc",
                table: "IssuePriorityHistory",
                columns: new[] { "MaintenanceIssueId", "ChangedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceIssueReportLinks_FaultReportId",
                table: "MaintenanceIssueReportLinks",
                column: "FaultReportId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceIssueReportLinks_LinkedByUserId",
                table: "MaintenanceIssueReportLinks",
                column: "LinkedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceIssueReportLinks_MaintenanceIssueId",
                table: "MaintenanceIssueReportLinks",
                column: "MaintenanceIssueId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceIssues_AssignedByUserId",
                table: "MaintenanceIssues",
                column: "AssignedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceIssues_CreatedByUserId",
                table: "MaintenanceIssues",
                column: "CreatedByUserId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceIssues_CurrentAssigneeId",
                table: "MaintenanceIssues",
                column: "CurrentAssigneeId");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceIssues_Reference",
                table: "MaintenanceIssues",
                column: "Reference",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_TriageReviews_FaultReportId_ReviewedAtUtc",
                table: "TriageReviews",
                columns: new[] { "FaultReportId", "ReviewedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_TriageReviews_ReviewerId",
                table: "TriageReviews",
                column: "ReviewerId");

            migrationBuilder.CreateIndex(
                name: "IX_UnrelatedReportDecisions_ReportIdHigh",
                table: "UnrelatedReportDecisions",
                column: "ReportIdHigh");

            migrationBuilder.CreateIndex(
                name: "IX_UnrelatedReportDecisions_ReviewerId",
                table: "UnrelatedReportDecisions",
                column: "ReviewerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IssueAssignmentHistory");

            migrationBuilder.DropTable(
                name: "IssuePriorityHistory");

            migrationBuilder.DropTable(
                name: "MaintenanceIssueReportLinks");

            migrationBuilder.DropTable(
                name: "TriageReviews");

            migrationBuilder.DropTable(
                name: "UnrelatedReportDecisions");

            migrationBuilder.DropTable(
                name: "MaintenanceIssues");

            migrationBuilder.DropColumn(
                name: "ConcurrencyToken",
                table: "FaultReports");
        }
    }
}

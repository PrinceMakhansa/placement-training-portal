using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace PlacementPortal.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "question_report",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    question_id = table.Column<int>(type: "integer", nullable: false),
                    reported_by_id = table.Column<int>(type: "integer", nullable: false),
                    reason = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    details = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "open"),
                    resolved_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_question_report", x => x.id);
                    table.CheckConstraint("ck_question_report_reason", "reason IN ('wrong-answer', 'typo', 'ambiguous', 'duplicate', 'other')");
                    table.CheckConstraint("ck_question_report_status", "status IN ('open', 'resolved', 'dismissed')");
                    table.ForeignKey(
                        name: "fk_question_report_question_question_id",
                        column: x => x.question_id,
                        principalTable: "question",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_question_report_user_reported_by_id",
                        column: x => x.reported_by_id,
                        principalTable: "user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_question_report_question_id_reported_by_id",
                table: "question_report",
                columns: new[] { "question_id", "reported_by_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_question_report_reported_by_id",
                table: "question_report",
                column: "reported_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_question_report_status",
                table: "question_report",
                column: "status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "question_report");
        }
    }
}

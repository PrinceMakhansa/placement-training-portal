using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace PlacementPortal.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMockInterviews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "mock_interview_session",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    user_id = table.Column<int>(type: "integer", nullable: false),
                    topics = table.Column<string>(type: "jsonb", nullable: false),
                    question_count = table.Column<int>(type: "integer", nullable: false),
                    question_ids = table.Column<string>(type: "jsonb", nullable: false),
                    total_self_score = table.Column<decimal>(type: "numeric(4,2)", precision: 4, scale: 2, nullable: true),
                    started_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()"),
                    completed_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mock_interview_session", x => x.id);
                    table.CheckConstraint("ck_mock_interview_session_question_count", "question_count BETWEEN 3 AND 10");
                    table.ForeignKey(
                        name: "fk_mock_interview_session_user_user_id",
                        column: x => x.user_id,
                        principalTable: "user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "mock_interview_answer",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    session_id = table.Column<int>(type: "integer", nullable: false),
                    question_id = table.Column<int>(type: "integer", nullable: false),
                    response_notes = table.Column<string>(type: "text", nullable: true),
                    checklist_self_scores = table.Column<string>(type: "jsonb", nullable: true),
                    self_rating = table.Column<int>(type: "integer", nullable: true),
                    duration_seconds = table.Column<int>(type: "integer", nullable: true),
                    updated_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_mock_interview_answer", x => x.id);
                    table.CheckConstraint("ck_mock_interview_answer_self_rating", "self_rating IS NULL OR self_rating BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "fk_mock_interview_answer_mock_interview_session_session_id",
                        column: x => x.session_id,
                        principalTable: "mock_interview_session",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_mock_interview_answer_question_question_id",
                        column: x => x.question_id,
                        principalTable: "question",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_mock_interview_answer_question_id",
                table: "mock_interview_answer",
                column: "question_id");

            migrationBuilder.CreateIndex(
                name: "ix_mock_interview_answer_session_id_question_id",
                table: "mock_interview_answer",
                columns: new[] { "session_id", "question_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_mock_interview_session_user_id_completed_at",
                table: "mock_interview_session",
                columns: new[] { "user_id", "completed_at" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "mock_interview_answer");

            migrationBuilder.DropTable(
                name: "mock_interview_session");
        }
    }
}

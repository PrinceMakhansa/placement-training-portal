using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlacementPortal.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddQuestionCheckConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddCheckConstraint(
                name: "ck_question_difficulty",
                table: "question",
                sql: "difficulty IN ('easy', 'medium', 'hard')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_question_source",
                table: "question",
                sql: "source IN ('admin', 'community')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_question_status",
                table: "question",
                sql: "status IN ('approved', 'pending', 'rejected')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_question_type",
                table: "question",
                sql: "type IN ('mcq', 'coding', 'interview-prompt')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_question_difficulty",
                table: "question");

            migrationBuilder.DropCheckConstraint(
                name: "ck_question_source",
                table: "question");

            migrationBuilder.DropCheckConstraint(
                name: "ck_question_status",
                table: "question");

            migrationBuilder.DropCheckConstraint(
                name: "ck_question_type",
                table: "question");
        }
    }
}

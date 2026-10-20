using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace PlacementPortal.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTestConfig : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "test",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    created_by_id = table.Column<int>(type: "integer", nullable: false),
                    topics = table.Column<string>(type: "jsonb", nullable: false),
                    type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    difficulty = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    question_count = table.Column<int>(type: "integer", nullable: false),
                    time_limit_minutes = table.Column<int>(type: "integer", nullable: false),
                    mode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false, defaultValue: "normal"),
                    created_at = table.Column<DateTime>(type: "timestamp with time zone", nullable: false, defaultValueSql: "now()")
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_test", x => x.id);
                    table.CheckConstraint("ck_test_difficulty", "difficulty IS NULL OR difficulty IN ('easy', 'medium', 'hard')");
                    table.CheckConstraint("ck_test_mode", "mode IN ('normal', 'strict')");
                    table.CheckConstraint("ck_test_question_count", "question_count BETWEEN 5 AND 50");
                    table.CheckConstraint("ck_test_time_limit_minutes", "time_limit_minutes BETWEEN 5 AND 120");
                    table.CheckConstraint("ck_test_type", "type IN ('mcq', 'coding')");
                    table.ForeignKey(
                        name: "fk_test_user_created_by_id",
                        column: x => x.created_by_id,
                        principalTable: "user",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "test_question",
                columns: table => new
                {
                    test_id = table.Column<int>(type: "integer", nullable: false),
                    question_id = table.Column<int>(type: "integer", nullable: false),
                    order_index = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_test_question", x => new { x.test_id, x.question_id });
                    table.ForeignKey(
                        name: "fk_test_question_question_question_id",
                        column: x => x.question_id,
                        principalTable: "question",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "fk_test_question_test_test_id",
                        column: x => x.test_id,
                        principalTable: "test",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_test_created_by_id",
                table: "test",
                column: "created_by_id");

            migrationBuilder.CreateIndex(
                name: "ix_test_question_question_id",
                table: "test_question",
                column: "question_id");

            migrationBuilder.CreateIndex(
                name: "ix_test_question_test_id_order_index",
                table: "test_question",
                columns: new[] { "test_id", "order_index" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "test_question");

            migrationBuilder.DropTable(
                name: "test");
        }
    }
}

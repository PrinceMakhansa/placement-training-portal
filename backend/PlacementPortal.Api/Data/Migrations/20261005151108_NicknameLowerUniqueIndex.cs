using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace PlacementPortal.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class NicknameLowerUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_user_nickname",
                table: "user");

            migrationBuilder.Sql(
                "CREATE UNIQUE INDEX \"ix_user_nickname_lower\" ON \"user\" (lower(\"nickname\"));");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "DROP INDEX \"ix_user_nickname_lower\";");

            migrationBuilder.CreateIndex(
                name: "ix_user_nickname",
                table: "user",
                column: "nickname",
                unique: true);
        }
    }
}

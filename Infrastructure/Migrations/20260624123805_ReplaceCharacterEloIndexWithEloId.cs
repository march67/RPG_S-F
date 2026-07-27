using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BackBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReplaceCharacterEloIndexWithEloId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Characters_Elo",
                table: "Characters");

            migrationBuilder.CreateIndex(
                name: "IX_Characters_Elo_Id",
                table: "Characters",
                columns: new[] { "Elo", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Characters_Elo_Id",
                table: "Characters");

            migrationBuilder.CreateIndex(
                name: "IX_Characters_Elo",
                table: "Characters",
                column: "Elo");
        }
    }
}

using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BackBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCharacterCritChanceLevel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CritChanceLevel",
                table: "Characters",
                type: "integer",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CritChanceLevel",
                table: "Characters");
        }
    }
}

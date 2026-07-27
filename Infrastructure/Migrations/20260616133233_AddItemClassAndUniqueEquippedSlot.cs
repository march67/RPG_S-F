using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BackBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddItemClassAndUniqueEquippedSlot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Class",
                table: "Items",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE \"Items\" SET \"Class\" = c.\"Class\" FROM \"Characters\" c WHERE \"Items\".\"CharacterId\" = c.\"Id\";");

            migrationBuilder.AlterColumn<int>(
                name: "Class",
                table: "Items",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Items_CharacterId_Slot",
                table: "Items",
                columns: new[] { "CharacterId", "Slot" },
                unique: true,
                filter: "\"IsEquipped\" = true");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Items_CharacterId_Slot",
                table: "Items");

            migrationBuilder.DropColumn(
                name: "Class",
                table: "Items");
        }
    }
}

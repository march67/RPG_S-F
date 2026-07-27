using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace BackBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddEnemiesTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Enemies",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Description = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Class = table.Column<int>(type: "integer", nullable: false),
                    Level = table.Column<int>(type: "integer", nullable: false),
                    StrengthLevel = table.Column<int>(type: "integer", nullable: false),
                    AgilityLevel = table.Column<int>(type: "integer", nullable: false),
                    IntelligenceLevel = table.Column<int>(type: "integer", nullable: false),
                    CritChanceLevel = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Enemies", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "Enemies",
                columns: new[] { "Id", "AgilityLevel", "Class", "CritChanceLevel", "Description", "IntelligenceLevel", "Level", "Name", "StrengthLevel" },
                values: new object[,]
                {
                    { new Guid("aaaaaaaa-0000-0000-0000-000000000001"), 1, 1, 1, "A scrawny goblin swinging a rusted blade.", 1, 1, "Goblin Grunt", 1 },
                    { new Guid("aaaaaaaa-0000-0000-0000-000000000002"), 2, 2, 1, "A nimble bandit who strikes from the brush.", 1, 2, "Forest Sneak", 1 },
                    { new Guid("aaaaaaaa-0000-0000-0000-000000000003"), 1, 3, 1, "A novice spellcaster muttering ill omens.", 3, 3, "Novice Cultist", 1 },
                    { new Guid("aaaaaaaa-0000-0000-0000-000000000004"), 2, 1, 1, "A snarling beast with bone-crushing jaws.", 1, 4, "Dire Wolf", 4 },
                    { new Guid("aaaaaaaa-0000-0000-0000-000000000005"), 5, 2, 2, "A road-haunting archer with a steady aim.", 1, 5, "Bandit Marksman", 2 },
                    { new Guid("aaaaaaaa-0000-0000-0000-000000000006"), 2, 3, 2, "An icy mage shrouded in winter mist.", 6, 6, "Frost Conjurer", 1 },
                    { new Guid("aaaaaaaa-0000-0000-0000-000000000007"), 3, 1, 2, "A battle-scarred raider with brutal swings.", 1, 8, "Veteran Brigand", 8 },
                    { new Guid("aaaaaaaa-0000-0000-0000-000000000008"), 3, 3, 3, "A masterful mage commanding raw arcane fury.", 10, 10, "Arcane Adept", 2 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Enemies");
        }
    }
}

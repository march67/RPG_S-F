using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BackBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SwitchCharacterAttributesToLevelCounters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "StrengthLevel",
                table: "Characters",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "AgilityLevel",
                table: "Characters",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "IntelligenceLevel",
                table: "Characters",
                type: "integer",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.Sql(@"
                UPDATE ""Characters""
                SET ""StrengthLevel"" = GREATEST(""Strength"" - CASE ""Class""
                        WHEN 1 THEN 14
                        WHEN 2 THEN 8
                        WHEN 3 THEN 5
                    END + 1, 1),
                    ""AgilityLevel"" = GREATEST(""Agility"" - CASE ""Class""
                        WHEN 1 THEN 6
                        WHEN 2 THEN 14
                        WHEN 3 THEN 7
                    END + 1, 1),
                    ""IntelligenceLevel"" = GREATEST(""Intelligence"" - CASE ""Class""
                        WHEN 1 THEN 4
                        WHEN 2 THEN 6
                        WHEN 3 THEN 14
                    END + 1, 1);
            ");

            migrationBuilder.DropColumn(
                name: "Strength",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Agility",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "Intelligence",
                table: "Characters");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Strength",
                table: "Characters",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Agility",
                table: "Characters",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Intelligence",
                table: "Characters",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.Sql(@"
                UPDATE ""Characters""
                SET ""Strength"" = ""StrengthLevel"" - 1 + CASE ""Class""
                        WHEN 1 THEN 14
                        WHEN 2 THEN 8
                        WHEN 3 THEN 5
                    END,
                    ""Agility"" = ""AgilityLevel"" - 1 + CASE ""Class""
                        WHEN 1 THEN 6
                        WHEN 2 THEN 14
                        WHEN 3 THEN 7
                    END,
                    ""Intelligence"" = ""IntelligenceLevel"" - 1 + CASE ""Class""
                        WHEN 1 THEN 4
                        WHEN 2 THEN 6
                        WHEN 3 THEN 14
                    END;
            ");

            migrationBuilder.DropColumn(
                name: "StrengthLevel",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "AgilityLevel",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "IntelligenceLevel",
                table: "Characters");
        }
    }
}

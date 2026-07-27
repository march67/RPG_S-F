using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BackBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCombatLogsTable : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CombatLogs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CharacterId = table.Column<Guid>(type: "uuid", nullable: false),
                    CombatType = table.Column<int>(type: "integer", nullable: false),
                    OpponentName = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    MonsterId = table.Column<Guid>(type: "uuid", nullable: true),
                    OpponentCharacterId = table.Column<Guid>(type: "uuid", nullable: true),
                    Outcome = table.Column<int>(type: "integer", nullable: false),
                    IsAttacker = table.Column<bool>(type: "boolean", nullable: false),
                    TotalTurns = table.Column<int>(type: "integer", nullable: false),
                    Turns = table.Column<string>(type: "jsonb", nullable: false),
                    ExperienceGained = table.Column<int>(type: "integer", nullable: false),
                    GoldGained = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CombatLogs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CombatLogs_Characters_CharacterId",
                        column: x => x.CharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CombatLogs_Characters_OpponentCharacterId",
                        column: x => x.OpponentCharacterId,
                        principalTable: "Characters",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CombatLogs_CharacterId_CreatedAt",
                table: "CombatLogs",
                columns: new[] { "CharacterId", "CreatedAt" },
                descending: new[] { false, true });

            migrationBuilder.CreateIndex(
                name: "IX_CombatLogs_OpponentCharacterId",
                table: "CombatLogs",
                column: "OpponentCharacterId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CombatLogs");
        }
    }
}

using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BackBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ReworkCharacterEnergy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaxEnergy",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "LastEnergyRefresh",
                table: "Characters");

            migrationBuilder.RenameColumn(
                name: "CurrentEnergy",
                table: "Characters",
                newName: "Energy");

            migrationBuilder.AddColumn<DateTime>(
                name: "EnergyUpdatedAt",
                table: "Characters",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.Sql("UPDATE \"Characters\" SET \"Energy\" = 60, \"EnergyUpdatedAt\" = now();");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EnergyUpdatedAt",
                table: "Characters");

            migrationBuilder.RenameColumn(
                name: "Energy",
                table: "Characters",
                newName: "CurrentEnergy");

            migrationBuilder.AddColumn<int>(
                name: "MaxEnergy",
                table: "Characters",
                type: "integer",
                nullable: false,
                defaultValue: 30);

            migrationBuilder.AddColumn<DateOnly>(
                name: "LastEnergyRefresh",
                table: "Characters",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(2000, 1, 1));
        }
    }
}

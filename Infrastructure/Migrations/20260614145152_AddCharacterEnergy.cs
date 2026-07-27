using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BackBase.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCharacterEnergy : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CurrentEnergy",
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

            migrationBuilder.AddColumn<int>(
                name: "MaxEnergy",
                table: "Characters",
                type: "integer",
                nullable: false,
                defaultValue: 30);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CurrentEnergy",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "LastEnergyRefresh",
                table: "Characters");

            migrationBuilder.DropColumn(
                name: "MaxEnergy",
                table: "Characters");
        }
    }
}

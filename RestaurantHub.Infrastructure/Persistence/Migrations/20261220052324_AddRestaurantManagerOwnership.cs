using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantHub.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261220052324_AddRestaurantManagerOwnership : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "ManagerId",
            table: "Restaurants",
            type: "nvarchar(450)",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_Restaurants_ManagerId",
            table: "Restaurants",
            column: "ManagerId");

        migrationBuilder.AddForeignKey(
            name: "FK_Restaurants_AspNetUsers_ManagerId",
            table: "Restaurants",
            column: "ManagerId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_Restaurants_AspNetUsers_ManagerId",
            table: "Restaurants");

        migrationBuilder.DropIndex(
            name: "IX_Restaurants_ManagerId",
            table: "Restaurants");

        migrationBuilder.DropColumn(
            name: "ManagerId",
            table: "Restaurants");
    }
}

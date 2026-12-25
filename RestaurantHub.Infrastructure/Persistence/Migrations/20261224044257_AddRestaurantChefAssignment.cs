using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantHub.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261224044257_AddRestaurantChefAssignment : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "RestaurantChefs",
            columns: table => new
            {
                RestaurantId = table.Column<int>(type: "int", nullable: false),
                ChefId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                AssignedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RestaurantChefs", x => new { x.RestaurantId, x.ChefId });
                table.ForeignKey(
                    name: "FK_RestaurantChefs_AspNetUsers_ChefId",
                    column: x => x.ChefId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RestaurantChefs_Restaurants_RestaurantId",
                    column: x => x.RestaurantId,
                    principalTable: "Restaurants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_RestaurantChefs_ChefId",
            table: "RestaurantChefs",
            column: "ChefId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "RestaurantChefs");
    }
}

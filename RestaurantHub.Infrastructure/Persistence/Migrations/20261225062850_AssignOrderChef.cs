using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantHub.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261225062850_AssignOrderChef : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "AssignedChefId",
            table: "Orders",
            type: "nvarchar(max)",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "AssignedChefId",
            table: "Orders");
    }
}

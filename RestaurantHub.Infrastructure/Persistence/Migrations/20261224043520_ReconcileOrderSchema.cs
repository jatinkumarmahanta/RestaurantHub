
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RestaurantHub.Infrastructure.Persistence.Migrations;

public partial class _20261224043520_ReconcileOrderSchema : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Fresh installations still have the original singular table names.
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'dbo.Orders', N'U') IS NULL AND OBJECT_ID(N'dbo.[Order]', N'U') IS NOT NULL
                EXEC sp_rename N'dbo.[Order]', N'Orders';
            IF OBJECT_ID(N'dbo.OrderItems', N'U') IS NULL AND OBJECT_ID(N'dbo.OrderItem', N'U') IS NOT NULL
                EXEC sp_rename N'dbo.OrderItem', N'OrderItems';
            """);

        // Drop existing foreign keys from the already-renamed tables.
        migrationBuilder.DropForeignKey(
            name: "FK_Order_Restaurants_RestaurantId",
            table: "Orders");

        migrationBuilder.DropForeignKey(
            name: "FK_OrderItem_MenuItems_MenuItemId",
            table: "OrderItems");

        migrationBuilder.DropForeignKey(
            name: "FK_OrderItem_Order_OrderId",
            table: "OrderItems");

        // Recreate primary keys with EF's current naming convention.
        migrationBuilder.DropPrimaryKey(
            name: "PK_Order",
            table: "Orders");

        migrationBuilder.DropPrimaryKey(
            name: "PK_OrderItem",
            table: "OrderItems");

        migrationBuilder.DropIndex(
            name: "IX_Order_RestaurantId",
            table: "Orders");

        // Rename existing indexes without renaming the tables.
        migrationBuilder.RenameIndex(
            name: "IX_OrderItem_OrderId",
            table: "OrderItems",
            newName: "IX_OrderItems_OrderId");

        migrationBuilder.RenameIndex(
            name: "IX_OrderItem_MenuItemId",
            table: "OrderItems",
            newName: "IX_OrderItems_MenuItemId");

        // Change CustomerId to support the Identity foreign key and index.
        migrationBuilder.AlterColumn<string>(
            name: "CustomerId",
            table: "Orders",
            type: "nvarchar(450)",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(max)");

        migrationBuilder.AddPrimaryKey(
            name: "PK_Orders",
            table: "Orders",
            column: "Id");

        migrationBuilder.AddPrimaryKey(
            name: "PK_OrderItems",
            table: "OrderItems",
            column: "Id");

        // Performance indexes.
        migrationBuilder.CreateIndex(
            name: "IX_Orders_CustomerId_CreatedAtUtc",
            table: "Orders",
            columns: new[] { "CustomerId", "CreatedAtUtc" });

        migrationBuilder.CreateIndex(
            name: "IX_Orders_RestaurantId_Status",
            table: "Orders",
            columns: new[] { "RestaurantId", "Status" });

        // Restore foreign keys with the intended delete behavior.
        migrationBuilder.AddForeignKey(
            name: "FK_OrderItems_MenuItems_MenuItemId",
            table: "OrderItems",
            column: "MenuItemId",
            principalTable: "MenuItems",
            principalColumn: "Id",
            onDelete: ReferentialAction.SetNull);

        migrationBuilder.AddForeignKey(
            name: "FK_OrderItems_Orders_OrderId",
            table: "OrderItems",
            column: "OrderId",
            principalTable: "Orders",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_Orders_AspNetUsers_CustomerId",
            table: "Orders",
            column: "CustomerId",
            principalTable: "AspNetUsers",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);

        migrationBuilder.AddForeignKey(
            name: "FK_Orders_Restaurants_RestaurantId",
            table: "Orders",
            column: "RestaurantId",
            principalTable: "Restaurants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Restrict);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey(
            name: "FK_OrderItems_MenuItems_MenuItemId",
            table: "OrderItems");

        migrationBuilder.DropForeignKey(
            name: "FK_OrderItems_Orders_OrderId",
            table: "OrderItems");

        migrationBuilder.DropForeignKey(
            name: "FK_Orders_AspNetUsers_CustomerId",
            table: "Orders");

        migrationBuilder.DropForeignKey(
            name: "FK_Orders_Restaurants_RestaurantId",
            table: "Orders");

        migrationBuilder.DropPrimaryKey(
            name: "PK_Orders",
            table: "Orders");

        migrationBuilder.DropPrimaryKey(
            name: "PK_OrderItems",
            table: "OrderItems");

        migrationBuilder.DropIndex(
            name: "IX_Orders_CustomerId_CreatedAtUtc",
            table: "Orders");

        migrationBuilder.DropIndex(
            name: "IX_Orders_RestaurantId_Status",
            table: "Orders");

        migrationBuilder.RenameIndex(
            name: "IX_OrderItems_OrderId",
            table: "OrderItems",
            newName: "IX_OrderItem_OrderId");

        migrationBuilder.RenameIndex(
            name: "IX_OrderItems_MenuItemId",
            table: "OrderItems",
            newName: "IX_OrderItem_MenuItemId");

        migrationBuilder.AlterColumn<string>(
            name: "CustomerId",
            table: "Orders",
            type: "nvarchar(max)",
            nullable: false,
            oldClrType: typeof(string),
            oldType: "nvarchar(450)");

        migrationBuilder.AddPrimaryKey(
            name: "PK_Order",
            table: "Orders",
            column: "Id");

        migrationBuilder.AddPrimaryKey(
            name: "PK_OrderItem",
            table: "OrderItems",
            column: "Id");

        migrationBuilder.CreateIndex(
            name: "IX_Order_RestaurantId",
            table: "Orders",
            column: "RestaurantId");

        migrationBuilder.AddForeignKey(
            name: "FK_Order_Restaurants_RestaurantId",
            table: "Orders",
            column: "RestaurantId",
            principalTable: "Restaurants",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);

        migrationBuilder.AddForeignKey(
            name: "FK_OrderItem_MenuItems_MenuItemId",
            table: "OrderItems",
            column: "MenuItemId",
            principalTable: "MenuItems",
            principalColumn: "Id");

        migrationBuilder.AddForeignKey(
            name: "FK_OrderItem_Order_OrderId",
            table: "OrderItems",
            column: "OrderId",
            principalTable: "Orders",
            principalColumn: "Id",
            onDelete: ReferentialAction.Cascade);
    }
}

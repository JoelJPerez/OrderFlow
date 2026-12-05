using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddChangeTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Las filas existentes quedan marcadas con el instante de la migración: el primer
            // sync las copia todas. Desde aquí la asigna AppDbContext en cada SaveChanges.
            migrationBuilder.AddColumn<DateTime>(
                name: "ChangedAt",
                table: "Users",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<DateTime>(
                name: "ChangedAt",
                table: "Tenants",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<DateTime>(
                name: "ChangedAt",
                table: "Products",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<DateTime>(
                name: "ChangedAt",
                table: "Orders",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<DateTime>(
                name: "ChangedAt",
                table: "OrderItems",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<DateTime>(
                name: "ChangedAt",
                table: "InventoryMovements",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.AddColumn<DateTime>(
                name: "ChangedAt",
                table: "InventoryItems",
                type: "timestamp with time zone",
                nullable: false,
                defaultValueSql: "now()");

            migrationBuilder.CreateIndex(
                name: "IX_Products_ChangedAt_Id",
                table: "Products",
                columns: new[] { "ChangedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_Orders_ChangedAt_Id",
                table: "Orders",
                columns: new[] { "ChangedAt", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryMovements_ChangedAt_Id",
                table: "InventoryMovements",
                columns: new[] { "ChangedAt", "Id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Products_ChangedAt_Id",
                table: "Products");

            migrationBuilder.DropIndex(
                name: "IX_Orders_ChangedAt_Id",
                table: "Orders");

            migrationBuilder.DropIndex(
                name: "IX_InventoryMovements_ChangedAt_Id",
                table: "InventoryMovements");

            migrationBuilder.DropColumn(
                name: "ChangedAt",
                table: "Users");

            migrationBuilder.DropColumn(
                name: "ChangedAt",
                table: "Tenants");

            migrationBuilder.DropColumn(
                name: "ChangedAt",
                table: "Products");

            migrationBuilder.DropColumn(
                name: "ChangedAt",
                table: "Orders");

            migrationBuilder.DropColumn(
                name: "ChangedAt",
                table: "OrderItems");

            migrationBuilder.DropColumn(
                name: "ChangedAt",
                table: "InventoryMovements");

            migrationBuilder.DropColumn(
                name: "ChangedAt",
                table: "InventoryItems");
        }
    }
}

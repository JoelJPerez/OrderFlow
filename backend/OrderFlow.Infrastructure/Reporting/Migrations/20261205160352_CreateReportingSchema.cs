using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderFlow.Infrastructure.Reporting.Migrations
{
    /// <inheritdoc />
    public partial class CreateReportingSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "rpt");

            migrationBuilder.CreateTable(
                name: "DimDate",
                schema: "rpt",
                columns: table => new
                {
                    DateKey = table.Column<int>(type: "int", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Year = table.Column<int>(type: "int", nullable: false),
                    Quarter = table.Column<int>(type: "int", nullable: false),
                    Month = table.Column<int>(type: "int", nullable: false),
                    Day = table.Column<int>(type: "int", nullable: false),
                    WeekStart = table.Column<DateOnly>(type: "date", nullable: false),
                    MonthStart = table.Column<DateOnly>(type: "date", nullable: false),
                    DayNumber = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DimDate", x => x.DateKey);
                });

            migrationBuilder.CreateTable(
                name: "DimProduct",
                schema: "rpt",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sku = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsDeleted = table.Column<bool>(type: "bit", nullable: false),
                    SourceStamp = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DimProduct", x => new { x.TenantId, x.ProductId });
                });

            migrationBuilder.CreateTable(
                name: "FactInventoryMovement",
                schema: "rpt",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    MovementId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Type = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    QuantityChange = table.Column<int>(type: "int", nullable: false),
                    OccurredAt = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    OccurredDateKey = table.Column<int>(type: "int", nullable: false, computedColumnSql: "YEAR([OccurredAt]) * 10000 + MONTH([OccurredAt]) * 100 + DAY([OccurredAt])", stored: true),
                    SourceStamp = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FactInventoryMovement", x => new { x.TenantId, x.MovementId });
                });

            migrationBuilder.CreateTable(
                name: "FactOrder",
                schema: "rpt",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderNumber = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    Total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    Units = table.Column<int>(type: "int", nullable: false),
                    LineCount = table.Column<int>(type: "int", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    ConfirmedAt = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    ShippedAt = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    DeliveredAt = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    CancelledAt = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    CreatedDateKey = table.Column<int>(type: "int", nullable: false, computedColumnSql: "YEAR([CreatedAt]) * 10000 + MONTH([CreatedAt]) * 100 + DAY([CreatedAt])", stored: true),
                    DeliveredDateKey = table.Column<int>(type: "int", nullable: true, computedColumnSql: "YEAR([DeliveredAt]) * 10000 + MONTH([DeliveredAt]) * 100 + DAY([DeliveredAt])", stored: true),
                    HoursToConfirm = table.Column<double>(type: "float", nullable: true, computedColumnSql: "CAST(DATEDIFF_BIG(SECOND, [CreatedAt], [ConfirmedAt]) AS float) / 3600.0", stored: true),
                    HoursToShip = table.Column<double>(type: "float", nullable: true, computedColumnSql: "CAST(DATEDIFF_BIG(SECOND, [ConfirmedAt], [ShippedAt]) AS float) / 3600.0", stored: true),
                    HoursInTransit = table.Column<double>(type: "float", nullable: true, computedColumnSql: "CAST(DATEDIFF_BIG(SECOND, [ShippedAt], [DeliveredAt]) AS float) / 3600.0", stored: true),
                    LeadTimeHours = table.Column<double>(type: "float", nullable: true, computedColumnSql: "CAST(DATEDIFF_BIG(SECOND, [CreatedAt], [DeliveredAt]) AS float) / 3600.0", stored: true),
                    SourceStamp = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FactOrder", x => new { x.TenantId, x.OrderId });
                });

            migrationBuilder.CreateTable(
                name: "FactOrderLine",
                schema: "rpt",
                columns: table => new
                {
                    TenantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderLineId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    OrderId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ProductId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Sku = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ProductName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Quantity = table.Column<int>(type: "int", nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LineTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false, computedColumnSql: "CAST([Quantity] * [UnitPrice] AS decimal(18, 2))", stored: true),
                    SourceStamp = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false),
                    SyncedAt = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FactOrderLine", x => new { x.TenantId, x.OrderLineId });
                });

            migrationBuilder.CreateTable(
                name: "SyncState",
                schema: "rpt",
                columns: table => new
                {
                    Stream = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    Watermark = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    LastSyncedAt = table.Column<DateTime>(type: "datetime2(6)", precision: 6, nullable: true),
                    LastRowsApplied = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SyncState", x => x.Stream);
                });

            migrationBuilder.CreateIndex(
                name: "IX_DimDate_Date",
                schema: "rpt",
                table: "DimDate",
                column: "Date",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FactInventoryMovement_TenantId_ProductId_OccurredDateKey",
                schema: "rpt",
                table: "FactInventoryMovement",
                columns: new[] { "TenantId", "ProductId", "OccurredDateKey" })
                .Annotation("SqlServer:Include", new[] { "Type", "QuantityChange" });

            migrationBuilder.CreateIndex(
                name: "IX_FactOrder_TenantId_CreatedDateKey",
                schema: "rpt",
                table: "FactOrder",
                columns: new[] { "TenantId", "CreatedDateKey" })
                .Annotation("SqlServer:Include", new[] { "Status", "Total", "Units" });

            migrationBuilder.CreateIndex(
                name: "IX_FactOrder_TenantId_DeliveredDateKey",
                schema: "rpt",
                table: "FactOrder",
                columns: new[] { "TenantId", "DeliveredDateKey" })
                .Annotation("SqlServer:Include", new[] { "HoursToConfirm", "HoursToShip", "HoursInTransit", "LeadTimeHours" });

            migrationBuilder.CreateIndex(
                name: "IX_FactOrderLine_TenantId_OrderId",
                schema: "rpt",
                table: "FactOrderLine",
                columns: new[] { "TenantId", "OrderId" })
                .Annotation("SqlServer:Include", new[] { "ProductId", "Quantity", "LineTotal" });

            // Calendario 2000–2099 generado en SQL. WeekStart (lunes) sale de los días desde
            // 1900-01-01, que fue lunes: así no depende de @@DATEFIRST ni del idioma del login.
            migrationBuilder.Sql("""
                WITH n AS (
                    SELECT TOP (DATEDIFF(DAY, '20000101', '21000101'))
                           ROW_NUMBER() OVER (ORDER BY (SELECT NULL)) - 1 AS i
                    FROM sys.all_objects AS a CROSS JOIN sys.all_objects AS b
                )
                INSERT INTO rpt.DimDate
                    (DateKey, [Date], [Year], [Quarter], [Month], [Day], WeekStart, MonthStart, DayNumber)
                SELECT YEAR(x.d) * 10000 + MONTH(x.d) * 100 + DAY(x.d), x.d, YEAR(x.d),
                       DATEPART(QUARTER, x.d), MONTH(x.d), DAY(x.d),
                       DATEADD(DAY, -(DATEDIFF(DAY, '19000101', x.d) % 7), x.d),
                       DATEFROMPARTS(YEAR(x.d), MONTH(x.d), 1), n.i
                FROM n
                CROSS APPLY (SELECT DATEADD(DAY, n.i, CAST('20000101' AS date)) AS d) AS x;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "DimDate",
                schema: "rpt");

            migrationBuilder.DropTable(
                name: "DimProduct",
                schema: "rpt");

            migrationBuilder.DropTable(
                name: "FactInventoryMovement",
                schema: "rpt");

            migrationBuilder.DropTable(
                name: "FactOrder",
                schema: "rpt");

            migrationBuilder.DropTable(
                name: "FactOrderLine",
                schema: "rpt");

            migrationBuilder.DropTable(
                name: "SyncState",
                schema: "rpt");
        }
    }
}

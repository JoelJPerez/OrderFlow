using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderFlow.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddDashboardReadModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Modelo de lectura del dashboard: pedidos agregados por tenant, día (UTC) y estado.
            // EF no crea vistas, así que va en SQL. AppDbContext le aplica el filtro de tenant.
            migrationBuilder.Sql("""
                CREATE VIEW "OrderDailyStats" AS
                SELECT o."TenantId",
                       (o."CreatedAt" AT TIME ZONE 'UTC')::date AS "Day",
                       o."Status",
                       COUNT(*)::integer AS "OrderCount",
                       SUM(o."Total") AS "TotalAmount"
                FROM "Orders" AS o
                WHERE NOT o."IsDeleted"
                GROUP BY o."TenantId", (o."CreatedAt" AT TIME ZONE 'UTC')::date, o."Status";
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""DROP VIEW IF EXISTS "OrderDailyStats";""");
        }
    }
}

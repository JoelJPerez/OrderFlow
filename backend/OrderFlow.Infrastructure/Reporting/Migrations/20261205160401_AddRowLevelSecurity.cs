using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace OrderFlow.Infrastructure.Reporting.Migrations
{
    /// <inheritdoc />
    public partial class AddRowLevelSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Segunda capa de aislamiento: SQL Server filtra cada fila por el tenant que la API
            // fija en SESSION_CONTEXT. Sin contexto no se ve nada (falla cerrado). El sync marca
            // su sesión con ReportingSync porque el MERGE necesita ver las filas de todos.
            migrationBuilder.Sql("""
                CREATE FUNCTION rpt.fn_TenantAccessPredicate(@TenantId uniqueidentifier)
                RETURNS TABLE
                WITH SCHEMABINDING
                AS
                RETURN
                    SELECT 1 AS AccessGranted
                    WHERE @TenantId = CAST(SESSION_CONTEXT(N'TenantId') AS uniqueidentifier)
                       OR CAST(SESSION_CONTEXT(N'ReportingSync') AS bit) = 1;
                """);

            // SCHEMABINDING = OFF: las migraciones futuras pueden alterar las tablas sin
            // desactivar la política primero
            migrationBuilder.Sql("""
                CREATE SECURITY POLICY rpt.TenantIsolationPolicy
                    ADD FILTER PREDICATE rpt.fn_TenantAccessPredicate(TenantId) ON rpt.DimProduct,
                    ADD FILTER PREDICATE rpt.fn_TenantAccessPredicate(TenantId) ON rpt.FactOrder,
                    ADD FILTER PREDICATE rpt.fn_TenantAccessPredicate(TenantId) ON rpt.FactOrderLine,
                    ADD FILTER PREDICATE rpt.fn_TenantAccessPredicate(TenantId) ON rpt.FactInventoryMovement
                WITH (STATE = ON, SCHEMABINDING = OFF);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP SECURITY POLICY rpt.TenantIsolationPolicy;");
            migrationBuilder.Sql("DROP FUNCTION rpt.fn_TenantAccessPredicate;");
        }
    }
}

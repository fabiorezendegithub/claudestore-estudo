using ClaudeStore.Api.Data;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ClaudeStore.Api.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20260711000001_AddReportsViews")]
    public partial class AddReportsViews : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR REPLACE VIEW "vwGetIncomesAndExpenses" AS
                SELECT
                    t."UserId",
                    EXTRACT(MONTH FROM t."PaidOrReceivedAt") AS "Month",
                    EXTRACT(YEAR FROM t."PaidOrReceivedAt") AS "Year",
                    SUM(CASE WHEN t."Type" = 1 THEN t."Amount" ELSE 0 END) AS "Incomes",
                    SUM(CASE WHEN t."Type" = 2 THEN t."Amount" ELSE 0 END) AS "Expenses"
                FROM "Transaction" t
                WHERE t."PaidOrReceivedAt" >= (CURRENT_DATE - INTERVAL '11 months')::date
                  AND t."PaidOrReceivedAt" < (CURRENT_DATE + INTERVAL '1 month')::date
                GROUP BY t."UserId",
                         EXTRACT(MONTH FROM t."PaidOrReceivedAt"),
                         EXTRACT(YEAR FROM t."PaidOrReceivedAt")
            """);

            migrationBuilder.Sql("""
                CREATE OR REPLACE VIEW "vwGetIncomesByCategory" AS
                SELECT
                    t."UserId",
                    c."Title" AS "Category",
                    EXTRACT(YEAR FROM t."PaidOrReceivedAt") AS "Year",
                    SUM(t."Amount") AS "Incomes"
                FROM "Transaction" t
                JOIN "Category" c ON t."CategoryId" = c."Id"
                WHERE t."PaidOrReceivedAt" >= (CURRENT_DATE - INTERVAL '11 months')::date
                  AND t."PaidOrReceivedAt" < (CURRENT_DATE + INTERVAL '1 month')::date
                  AND t."Type" = 1
                GROUP BY t."UserId",
                         c."Title",
                         EXTRACT(YEAR FROM t."PaidOrReceivedAt")
            """);

            migrationBuilder.Sql("""
                CREATE OR REPLACE VIEW "vwGetExpensesByCategory" AS
                SELECT
                    t."UserId",
                    c."Title" AS "Category",
                    EXTRACT(YEAR FROM t."PaidOrReceivedAt") AS "Year",
                    SUM(t."Amount") AS "Expenses"
                FROM "Transaction" t
                JOIN "Category" c ON t."CategoryId" = c."Id"
                WHERE t."PaidOrReceivedAt" >= (CURRENT_DATE - INTERVAL '11 months')::date
                  AND t."PaidOrReceivedAt" < (CURRENT_DATE + INTERVAL '1 month')::date
                  AND t."Type" = 2
                GROUP BY t."UserId",
                         c."Title",
                         EXTRACT(YEAR FROM t."PaidOrReceivedAt")
            """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW IF EXISTS \"vwGetExpensesByCategory\"");
            migrationBuilder.Sql("DROP VIEW IF EXISTS \"vwGetIncomesByCategory\"");
            migrationBuilder.Sql("DROP VIEW IF EXISTS \"vwGetIncomesAndExpenses\"");
        }
    }
}

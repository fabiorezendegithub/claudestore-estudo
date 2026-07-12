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
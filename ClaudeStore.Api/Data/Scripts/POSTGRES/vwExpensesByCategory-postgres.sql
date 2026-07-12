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
         EXTRACT(YEAR FROM t."PaidOrReceivedAt");

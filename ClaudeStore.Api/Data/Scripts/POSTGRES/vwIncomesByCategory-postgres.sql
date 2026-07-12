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
         EXTRACT(YEAR FROM t."PaidOrReceivedAt");

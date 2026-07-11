create or replace
view "vwGetIncomesAndExpenses" as
select
	t."UserId",
	extract(month from t."PaidOrReceivedAt") as "month",
	extract(year from t."PaidOrReceivedAt") as "year",
	sum(case when t."Type" = 1 then t."Amount" else 0 end) as "incomes",
	sum(case when t."Type" = 2 then t."Amount" else 0 end) as "expenses"
from
	"Transaction" t
where
	t."PaidOrReceivedAt" >= (CURRENT_DATE - interval '11 months')::date
	and t."PaidOrReceivedAt" < (CURRENT_DATE + interval '1 month')::date
group by
	t."UserId",
	extract(month from t."PaidOrReceivedAt"),
	extract(year from t."PaidOrReceivedAt")
using ClaudeStore.Api.Data;
using ClaudeStore.Core.Enums;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models.Reports;
using ClaudeStore.Core.Requests.Reports;
using ClaudeStore.Core.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClaudeStore.Api.Handlers;

public class ReportHandler(AppDbContext context) : IReportHandler
{
    public async Task<Response<List<IncomesAndExpenses>?>> GetIncomesAndExpensesReportAsync(GetIncomesAndExpensesRequest request)
    {
        try
        {
            var data = await context
                .IncomesAndExpenses
                .AsNoTracking()
                .Where(x => x.UserId == request.UserId)
                .OrderByDescending(x  => x.Year)
                .ThenBy(x  => x.Month)
                .ToListAsync();
        
            return new Response<List<IncomesAndExpenses>?>(data);
        }
        catch
        {
            return new Response<List<IncomesAndExpenses>?>(null, 500, "Não foi possível obter as entradas e saídas.");
        }
    }

    public async Task<Response<List<IncomesByCategory>?>> GetIncomesByCategoryReportAsync(GetIncomesByCategoryRequest request)
    {
        try
        {
            var data = await context
                .IncomesByCategories
                .AsNoTracking()
                .Where(x => x.UserId == request.UserId)
                .OrderByDescending(x  => x.Year)
                .ThenBy(x  => x.Category)
                .ToListAsync();
        
            return new Response<List<IncomesByCategory>?>(data);
        }
        catch
        {
            return new Response<List<IncomesByCategory>?>(null, 500, "Não foi possível obter as entradas por categoria.");
        }
    }

    public async Task<Response<List<ExpensesByCategory>?>> GetExpensesByCategoryReportAsync(GetExpensesByCategoryRequest request)
    {
        try
        {
            var data = await context
                .ExpensesByCategories
                .AsNoTracking()
                .Where(x => x.UserId == request.UserId)
                .OrderByDescending(x  => x.Year)
                .ThenBy(x  => x.Category)
                .ToListAsync();
        
            return new Response<List<ExpensesByCategory>?>(data);
        }
        catch
        {
            return new Response<List<ExpensesByCategory>?>(null, 500, "Não foi possível obter as saídas por categoria.");
        }
    }

    public async Task<Response<FinancialSummary?>> GetFinancialSummaryReportAsync(GetFinancialSummaryRequest request)
    {
        try
        {
            var now = DateTime.UtcNow;
            var startDate = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

            var incomes = await context
                .Transactions
                .AsNoTracking()
                .Where(x => x.UserId == request.UserId &&
                            x.PaidOrReceivedAt >= startDate &&
                            x.PaidOrReceivedAt <= now &&
                            x.Type == ETransactionType.Deposit)
                .SumAsync(x => x.Amount);

            var expenses = await context
                .Transactions
                .AsNoTracking()
                .Where(x => x.UserId == request.UserId &&
                            x.PaidOrReceivedAt >= startDate &&
                            x.PaidOrReceivedAt <= now &&
                            x.Type == ETransactionType.Withdraw)
                .SumAsync(x => x.Amount);

            var data = new FinancialSummary(request.UserId, incomes, expenses);
            return new Response<FinancialSummary?>(data);
        }
        catch
        {
            return new Response<FinancialSummary?>(null, 500, "Não foi possível obter o resultado financeiro");
        }
    }
}

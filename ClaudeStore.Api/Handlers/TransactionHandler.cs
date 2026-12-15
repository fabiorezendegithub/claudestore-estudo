using ClaudeStore.Api.Data;
using ClaudeStore.Core.Common.Extensions;
using ClaudeStore.Core.Enums;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Transactions;
using ClaudeStore.Core.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClaudeStore.Api.Handlers;

public class TransactionHandler(AppDbContext context) : ITransactionHandler
{
    public async Task<Response<Transaction?>> CreateAsync(CreateTransactionRequest request)
    {
        try
        {
            if (!await CategoryExistsAsync(request.CategoryId, request.UserId))
                return new Response<Transaction?>(null, 404, "Categoria não encontrada");

            if (request is { Type: ETransactionType.Withdraw, Amount: >= 0 })
                request.Amount *= -1;
            
            var transaction = new Transaction
            {
                UserId = request.UserId,
                Title = request.Title,
                Amount = request.Amount,
                Type = request.Type,
                PaidOrReceivedAt = AsUtc(request.PaidOrReceivedAt),
                CategoryId = request.CategoryId
            };

            await context.Transactions.AddAsync(transaction);
            await context.SaveChangesAsync();

            return new Response<Transaction?>(transaction, 201, $"Transação criada com sucesso.");
        }
        catch (Exception ex)
        {
            return new Response<Transaction?>(null, 500, $"Não foi possível criar a transação: {ex.Message}");
        }
    }

    public async Task<Response<Transaction?>> UpdateAsync(UpdateTransactionRequest request)
    {
        if (request is { Type: ETransactionType.Withdraw, Amount: >= 0 })
            request.Amount *= -1;
        
        try
        {
            var transaction = await context
                .Transactions
                .FirstOrDefaultAsync(x => x.Id == request.Id &&
                                     x.UserId == request.UserId);

            if (transaction is null)
                return new Response<Transaction?>(null, 404, "Transação não encontrada");

            if (!await CategoryExistsAsync(request.CategoryId, request.UserId))
                return new Response<Transaction?>(null, 404, "Categoria não encontrada");

            transaction.Title = request.Title;
            transaction.Amount = request.Amount;
            transaction.Type = request.Type;
            transaction.PaidOrReceivedAt = AsUtc(request.PaidOrReceivedAt);
            transaction.CategoryId = request.CategoryId;
            transaction.UpdateAtUtc = DateTime.UtcNow;

            context.Transactions.Update(transaction);
            await context.SaveChangesAsync();

            return new Response<Transaction?>(transaction, 200, "Transação atualizada com sucesso");
        }
        catch (Exception ex)
        {
            return new Response<Transaction?>(null, 500, $"Não foi possível atualizar a transação: {ex.Message}");
        }
    }

    public async Task<Response<Transaction?>> DeleteAsync(DeleteTransactionRequest request)
    {
        try
        {
            var transaction = await context
                .Transactions
                .FirstOrDefaultAsync(x => x.Id == request.Id &&
                                     x.UserId == request.UserId);

            if (transaction is null)
                return new Response<Transaction?>(null, 404, "Transação não encontrada");

            context.Transactions.Remove(transaction);
            await context.SaveChangesAsync();

            return new Response<Transaction?>(transaction, 200, "Transação removida com sucesso");
        }
        catch (Exception ex)
        {
            return new Response<Transaction?>(null, 500, $"Não foi possível remover a transação: {ex.Message}");
        }
    }

    public async Task<Response<Transaction?>> GetByIdAsync(GetByIdTransactionRequest request)
    {
        try
        {
            var transaction = await context
                .Transactions
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.Id == request.Id &&
                                     x.UserId == request.UserId);

            return transaction is null
                ? new Response<Transaction?>(null, 404, "Transação não encontrada")
                : new Response<Transaction?>(transaction, 200, "Transação encontrada com sucesso");
        }
        catch (Exception ex)
        {
            return new Response<Transaction?>(null, 500, $"Não foi possível obter a transação: {ex.Message}");
        }
    }

    public async Task<PagedResponse<List<Transaction>>> GetByPeriodAsync(GetTransactionByPeriodRequest request)
    {
        try
        {
            var startDate = AsUtc(request.StartDate) ?? DateTime.UtcNow.GetFirstDay();
            var endDate = AsUtc(request.EndDate) ?? DateTime.UtcNow.GetLastDay();

            var query = context
                .Transactions
                .AsNoTracking()
                .Where(x => x.UserId == request.UserId &&
                            x.CreatedAtUtc >= startDate &&
                            x.CreatedAtUtc <= endDate.GetEndOfDay())
                .OrderBy(x => x.CreatedAtUtc);

            var totalCount = await query.CountAsync();

            var transactions = await query
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .ToListAsync();

            return new PagedResponse<List<Transaction>>(transactions, totalCount, request.PageNumber, request.PageSize);
        }
        catch (Exception ex)
        {
            return new PagedResponse<List<Transaction>>(null, 500, $"Não foi possível obter as transações: {ex.Message}");
        }
    }

    private async Task<bool> CategoryExistsAsync(long categoryId, string userId)
    {
        return await context
            .Categories
            .AsNoTracking()
            .AnyAsync(x => x.Id == categoryId &&
                           x.UserId == userId);
    }

    private static DateTime? AsUtc(DateTime? date)
    {
        return date is null
            ? null
            : DateTime.SpecifyKind(date.Value, DateTimeKind.Utc);
    }
}

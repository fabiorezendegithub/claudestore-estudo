using ClaudeStore.Api.Common.Data;
using ClaudeStore.Api.Common.Logging;
using ClaudeStore.Api.Data;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClaudeStore.Api.Handlers;

public class CategoryHandler(AppDbContext context, IFailureLog failureLog) : ICategoryHandler
{
    public async Task<Response<Category?>> CreateAsync(CreateCategoryRequest request)
    {
        try
        {
            var category = new Category
            {
                UserId = request.UserId,
                Title = request.Title,
                Description = request.Description
            };

            await context.Categories.AddAsync(category);
            await context.SaveChangesAsync();

            return new Response<Category?>(category);

        }
        catch (Exception ex)
        {
            return new Response<Category?>(null, 500, $"Não foi possível criar uma categoria: {ex.Message}");
        }
    }

    public async Task<Response<Category?>> UpdateAsync(UpdateCategoryRequest request)
    {
        try
        {
            var category = await context
                .Categories
                .FirstOrDefaultAsync(x => x.Id == request.Id &&
                                     x.UserId == request.UserId);

            if (category is null) 
                return new Response<Category?>(null, 404, "Categoria não encontrada");

            category.Title = request.Title;
            category.Description = request.Description ?? string.Empty;
            category.UpdateAtUtc = DateTime.UtcNow;

            context.Categories.Update(category);
            await context.SaveChangesAsync();

            return new Response<Category?>(category, 200, "Categoria atualizada com sucesso");
        }
        catch (Exception ex)
        {
            return new Response<Category?>(null, 500, $"Não foi possível atualizar a categoria: {ex.Message}");
        }
    }

    public async Task<Response<Category?>> DeleteAsync(DeleteCategoryRequest request)
    {
        // Fora do try: os catch usam o nome (mensagem de bloqueio) e o Id (registro de falha).
        Category? category = null;

        try
        {
            category = await context
                .Categories
                .FirstOrDefaultAsync(x => x.Id == request.Id &&
                                     x.UserId == request.UserId);

            // Inexistente ou de outro usuário: mesma resposta (400), sem revelar lançamentos.
            if (category is null)
                return new Response<Category?>(null, 400, "Categoria não encontrada");

            var transactionCount = await CountTransactionsAsync(category.Id, request.UserId);

            if (transactionCount > 0)
                return new Response<Category?>(null, 409, BlockedMessage(category.Title, transactionCount));

            context.Categories.Remove(category);
            await context.SaveChangesAsync();

            return new Response<Category?>(category, 200, "Categoria removida com sucesso");
        }
        catch (DbUpdateException ex) when (category is not null && ForeignKeyViolation.IsForeignKeyViolation(ex))
        {
            // Corrida: um lançamento surgiu entre a checagem e o DELETE; a FK em RESTRICT barrou.
            // É bloqueio, não falha inesperada: sem registro de falha e sem o texto do PostgreSQL.
            // A checagem prévia deu 0, então conta de novo. O try é próprio porque o catch (Exception) abaixo
            // não captura o que é lançado aqui; se a contagem falhar, a mensagem sai sem número.
            int? transactionCount = null;
            try
            {
                transactionCount = await CountTransactionsAsync(category.Id, request.UserId);
            }
            catch (Exception)
            {
                // Quantidade não confirmada: o motivo do bloqueio já é conhecido.
            }

            return new Response<Category?>(null, 409, BlockedMessage(category.Title, transactionCount));
        }
        catch (DbUpdateConcurrencyException)
        {
            // Corrida: outro pedido excluiu a categoria depois da busca e o DELETE não afetou nenhuma linha.
            // Mesma resposta da categoria inexistente, sem registro de falha.
            return new Response<Category?>(null, 400, "Categoria não encontrada");
        }
        catch (Exception ex)
        {
            // Único ponto que chama o registro de falha; a resposta não leva ex.Message e Errors fica nulo.
            failureLog.Write(category?.Id ?? request.Id, request.UserNumericId, ex);
            return new Response<Category?>(null, 500, "Não foi possível remover a categoria");
        }
    }

    private Task<int> CountTransactionsAsync(long categoryId, string userId)
        => context
            .Transactions
            .CountAsync(x => x.CategoryId == categoryId &&
                             x.UserId == userId);

    // Sem quantidade confirmada (nula ou menor que 1), a mensagem sai sem número: nunca "0 lançamentos".
    internal static string BlockedMessage(string categoryTitle, int? transactionCount)
        => transactionCount switch
        {
            1 => $"Não é possível excluir a categoria {categoryTitle}: ela possui 1 lançamento. Exclua ou mova o lançamento antes.",
            > 1 => $"Não é possível excluir a categoria {categoryTitle}: ela possui {transactionCount} lançamentos. Exclua ou mova os lançamentos antes.",
            _ => $"Não é possível excluir a categoria {categoryTitle}: ela possui lançamentos. Exclua ou mova os lançamentos antes."
        };

    public async Task<Response<Category?>> GetByIdAsync(GetByIdCategoryRequest request)
    {
        try
        {
            var category = await context
            .Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == request.Id &&
                                     x.UserId == request.UserId);

            return category is null
                ? new Response<Category?>(null, 404, "Categoria não encontrada")
                : new Response<Category?>(category, 200, "Categoria encontrada com sucesso");
        }
        catch (Exception ex)
        {
            return new Response<Category?>(null, 500, $"Não foi possível obter a categoria: {ex.Message}");
        }

    }
    public async Task<PagedResponse<List<Category>>> GetAllAsync(GetAllCategoriesRequest request)
    {
        try
        {
            var query = context
                .Categories
                .AsNoTracking()
                .Where(x => x.UserId == request.UserId);

            var categories = await query
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .OrderBy(x => x.Title)
                .ToListAsync();

            var count = await query
                .CountAsync();

            return new PagedResponse<List<Category>>(categories, count, request.PageNumber, request.PageSize);
        }
        catch (Exception ex)
        {
            return new PagedResponse<List<Category>>(null, 500, $"Não foi possível obter as categorias: {ex.Message}");
        }

    }
}

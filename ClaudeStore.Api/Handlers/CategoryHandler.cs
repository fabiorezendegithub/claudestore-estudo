using ClaudeStore.Api.Data;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Responses;
using Microsoft.EntityFrameworkCore;

namespace ClaudeStore.Api.Handlers;

public class CategoryHandler(AppDbContext context) : ICategoryHandler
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
        try
        {
            var category = await context
                .Categories
                .FirstOrDefaultAsync(x => x.Id == request.Id &&
                                     x.UserId == request.UserId);

            if(category is null) 
                return new Response<Category?>(null, 404, "Categoria não encontrada");

            context.Categories.Remove(category);
            await context.SaveChangesAsync();

            return new Response<Category?>(category, 200, "Categoria removida com sucesso");
        }
        catch (Exception ex)
        {
            return new Response<Category?>(null, 500, $"Não foi possível remover a categoria: {ex.Message}");
        }
    }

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

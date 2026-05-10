using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Responses;

namespace ClaudeStore.Core.Handlers;

public interface ICategoryHandler
{
    Task<Response<Category?>>CreateAsync(CreateCategoryRequest request);
    Task<Response<Category?>>UpdateAsync(UpdateCategoryRequest request);
    Task<Response<Category?>>DeleteAsync(DeleteCategoryRequest request);
    Task<Response<Category?>>GetByIdAsync(GetByIdCategoryRequest request);
    Task<PagedResponse<List<Category>>>GetAllAsync(GetAllCategoriesRequest request);
}

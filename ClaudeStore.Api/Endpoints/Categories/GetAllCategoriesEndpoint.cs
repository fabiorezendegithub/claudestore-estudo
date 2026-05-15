using System.Security.Claims;
using ClaudeStore.Api.Common.Api;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Responses;
using Microsoft.AspNetCore.Mvc;

namespace ClaudeStore.Api.Endpoints.Categories;

public class GetAllCategoriesEndpoint : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/", HandleAsync)
    .WithName("Categories: Get All")
    .WithSummary("Obtém todas as categorias existentes")
    .WithDescription("Obtém todas as categorias existentes")
    .WithOrder(5)
    .Produces<PagedResponse<List<Category?>>>();
    }

    private static async Task<IResult> HandleAsync(
       ICategoryHandler handler,
       ClaimsPrincipal user,
       [FromQuery] int pageNumber = 1,
       [FromQuery] int pageSize = 10)
    {
        var request = new GetAllCategoriesRequest()
        {
            UserId = user.Identity?.Name ?? string.Empty,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        var result = await handler.GetAllAsync(request);

        return result.IsSuccess
            ? TypedResults.Ok(result)
            : TypedResults.BadRequest(result);
    }

}

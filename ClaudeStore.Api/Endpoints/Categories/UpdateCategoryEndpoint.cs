using System.Security.Claims;
using ClaudeStore.Api.Common.Api;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Responses;

namespace ClaudeStore.Api.Endpoints.Categories;

public class UpdateCategoryEndpoint : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/{id}", HandleAsync)
            .WithName("Categories: Update")
            .WithSummary("Atualiza uma categoria existente")
            .WithDescription("Atualiza uma categoria existente")
            .WithOrder(2)
            .Produces<Response<Category?>>();
    }

    private static async Task<IResult> HandleAsync(
       ICategoryHandler handler,
       UpdateCategoryRequest request,
       long id,
       ClaimsPrincipal user)
    {
        request.Id = id;
        request.UserId = user.Identity?.Name ?? string.Empty;

        var result = await handler.UpdateAsync(request);

        return result.IsSuccess
            ? TypedResults.Ok(result)
            : TypedResults.BadRequest(result);
    }
}

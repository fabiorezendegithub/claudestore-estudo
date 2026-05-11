using ClaudeStore.Api.Common.Api;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Categories;
using ClaudeStore.Core.Responses;

namespace ClaudeStore.Api.Endpoints.Categories;

public class DeleteCategoryEndpoint : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapDelete("/{id}", HandleAsync)
            .WithName("Categories: Delete")
            .WithSummary("Deleta uma categoria existente")
            .WithDescription("Deleta uma categoria existente")
            .WithOrder(3)
            .Produces<Response<Category?>>();
    }

    private static async Task<IResult> HandleAsync(
       ICategoryHandler handler,
       long id)
    {
        var request = new DeleteCategoryRequest
        {
            Id = id,
            UserId = "teste"
        };

        var result = await handler.DeleteAsync(request);

        return result.IsSuccess
            ? TypedResults.Ok(result)
            : TypedResults.BadRequest(result);
    }
}

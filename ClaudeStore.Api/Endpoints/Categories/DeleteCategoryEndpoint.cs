using System.Security.Claims;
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
            .Produces<Response<Category?>>()
            .Produces<Response<Category?>>(StatusCodes.Status409Conflict)
            .Produces<Response<Category?>>(StatusCodes.Status400BadRequest)
            .Produces<Response<Category?>>(StatusCodes.Status500InternalServerError);
    }

    internal static async Task<IResult> HandleAsync(
       ICategoryHandler handler,
       long id,
       ClaimsPrincipal user)
    {
        var request = new DeleteCategoryRequest
        {
            Id = id,
            UserId = user.Identity?.Name ?? string.Empty,
            UserNumericId = ReadNumericId(user)
        };

        var result = await handler.DeleteAsync(request);

        // Só a exclusão de categoria usa o status HTTP real (decisão C); qualquer outro código vira 500.
        return result.Code switch
        {
            200 => TypedResults.Ok(result),
            409 => TypedResults.Conflict(result),
            400 => TypedResults.BadRequest(result),
            _ => TypedResults.Json(result, statusCode: StatusCodes.Status500InternalServerError)
        };
    }

    private static long ReadNumericId(ClaimsPrincipal user)
        => long.TryParse(user.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
}

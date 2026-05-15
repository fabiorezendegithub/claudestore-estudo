using System.Security.Claims;
using ClaudeStore.Api.Common.Api;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models;
using ClaudeStore.Core.Requests.Transactions;
using ClaudeStore.Core.Responses;
using Microsoft.AspNetCore.Mvc;

namespace ClaudeStore.Api.Endpoints.Transactions;

public class GetTransactionsByPeriodEndpoint : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/", HandleAsync)
            .WithName("Transactions: Get By Period")
            .WithSummary("Obtém transações por período")
            .WithDescription("Obtém transações por período")
            .WithOrder(5)
            .Produces<PagedResponse<List<Transaction>>>();
    }

    private static async Task<IResult> HandleAsync(
        ITransactionHandler handler,
        ClaimsPrincipal user,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] DateTime? startDate = null,
        [FromQuery] DateTime? endDate = null)
    {
        var request = new GetTransactionByPeriodRequest
        {
            UserId = user.Identity?.Name ?? string.Empty,
            PageNumber = pageNumber,
            PageSize = pageSize,
            StartDate = startDate,
            EndDate = endDate
        };

        var result = await handler.GetByPeriodAsync(request);

        return result.IsSuccess
            ? TypedResults.Ok(result)
            : TypedResults.BadRequest(result);
    }
}

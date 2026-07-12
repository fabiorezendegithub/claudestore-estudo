using System.Security.Claims;
using ClaudeStore.Api.Common.Api;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models.Reports;
using ClaudeStore.Core.Requests.Reports;
using ClaudeStore.Core.Responses;

namespace ClaudeStore.Api.Endpoints.Reports;

public class GetIncomesAndExpensesEndpoint : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/incomes-expenses", HandleAsync)
            .Produces<Response<List<IncomesAndExpenses>?>>();
    }
    
    private static async Task<IResult> HandleAsync(
        ClaimsPrincipal user,
        IReportHandler handler)
    {
        var request = new GetIncomesAndExpensesRequest
        {
            UserId = user.Identity?.Name ?? string.Empty
        };

        var result = await handler.GetIncomesAndExpensesReportAsync(request);

        return result.IsSuccess
            ? TypedResults.Ok(result)
            : TypedResults.BadRequest(result);
    }
}
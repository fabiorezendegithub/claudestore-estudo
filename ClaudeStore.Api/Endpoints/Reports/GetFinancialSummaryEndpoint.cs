using System.Security.Claims;
using ClaudeStore.Api.Common.Api;
using ClaudeStore.Core.Handlers;
using ClaudeStore.Core.Models.Reports;
using ClaudeStore.Core.Requests.Reports;
using ClaudeStore.Core.Responses;

namespace ClaudeStore.Api.Endpoints.Reports;

public class GetFinancialSummaryEndpoint : IEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/summary", HandleAsync)
            .Produces<Response<FinancialSummary>>();
    }
    
    private static async Task<IResult> HandleAsync(
        ClaimsPrincipal user,
        IReportHandler handler)
    {
        var request = new GetFinancialSummaryRequest
        {
            UserId = user.Identity?.Name ?? string.Empty
        };
        
        var result = await handler.GetFinancialSummaryReportAsync(request);

        return result.IsSuccess
            ? TypedResults.Ok(result)
            : TypedResults.BadRequest(result);

    }
}
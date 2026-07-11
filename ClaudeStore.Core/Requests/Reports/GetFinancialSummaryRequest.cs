namespace ClaudeStore.Core.Requests.Reports;

public class GetFinancialSummaryRequest : Request
{
    public string UserId { get; set; } = string.Empty;
}
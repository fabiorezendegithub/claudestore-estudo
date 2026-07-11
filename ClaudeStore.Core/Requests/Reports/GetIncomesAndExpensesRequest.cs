namespace ClaudeStore.Core.Requests.Reports;

public class GetIncomesAndExpensesRequest : Request
{
    public string UserId { get; set; } = string.Empty;
}
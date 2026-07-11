namespace ClaudeStore.Core.Requests.Reports;

public class GetExpensesByCategoryRequest : Request
{
    public string UserId { get; set; } = string.Empty;
}
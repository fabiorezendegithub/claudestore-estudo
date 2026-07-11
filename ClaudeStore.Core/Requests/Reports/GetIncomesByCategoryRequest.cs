namespace ClaudeStore.Core.Requests.Reports;

public class GetIncomesByCategoryRequest : Request
{
    public string UserId { get; set; } = string.Empty;
}
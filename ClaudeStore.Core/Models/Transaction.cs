using ClaudeStore.Core.Enums;

namespace ClaudeStore.Core.Models;

public sealed class Transaction
{
    #region Keys
    public long Id { get; set; }
    #endregion

    #region Properties
    public string Title { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public ETransactionType Type { get; set; } = ETransactionType.Withdraw;
    public DateTime? PaidOrReceivedAt { get; set; }
    public string UserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdateAtUtc { get; set; } = DateTime.UtcNow;
    #endregion

    #region Navigation Properties
    public long CategoryId { get; set; }
    public Category? Category { get; set; }
    #endregion
}

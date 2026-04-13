namespace ClaudeStore.Core.Models;

public sealed class Category
{
    #region Keys
    public long Id { get; set; }
    #endregion

    #region Properties
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdateAtUtc { get; set; } = DateTime.UtcNow;
    #endregion

    #region Navigation Properties
    public ICollection<Transaction> Transactions { get; set; } = [];
    #endregion
}

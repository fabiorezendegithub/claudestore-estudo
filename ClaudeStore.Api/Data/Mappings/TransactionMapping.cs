using ClaudeStore.Core.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ClaudeStore.Api.Data.Mappings;

public class TransactionMapping : IEntityTypeConfiguration<Transaction>
{
    public void Configure(EntityTypeBuilder<Transaction> builder)
    {
        builder.ToTable("Transaction");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Title)
            .IsRequired(true)
            .HasColumnType("nvarchar")
            .HasMaxLength(80);

        builder.Property(x => x.Type)
            .IsRequired(true)
            .HasColumnType("smallint");

        builder.Property(x => x.Amount)
            .IsRequired(true)
            .HasColumnType("money");

        builder.Property(x => x.CreatedAtUtc)
            .IsRequired(true)
            .HasColumnType("datetime2");

        builder.Property(x => x.PaidOrReceivedAt)
            .IsRequired(false)
            .HasColumnType("datetime2");

        builder.Property(x => x.UserId)
            .IsRequired(true)
            .HasColumnType("nvarchar")
            .HasMaxLength(160);

        builder.Property(x => x.UpdateAtUtc)
            .IsRequired(true)
            .HasColumnType("datetime2");

        builder.Property(x => x.CategoryId)
            .IsRequired(true)
            .HasColumnType("bigint");

        builder.HasOne(x => x.Category)
            .WithMany(x => x.Transactions)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

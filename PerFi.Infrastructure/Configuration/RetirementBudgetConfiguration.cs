using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Configuration;

internal sealed class RetirementCategoryBudgetConfiguration : IEntityTypeConfiguration<RetirementCategoryBudgetEntity>
{
    public void Configure(EntityTypeBuilder<RetirementCategoryBudgetEntity> entity)
    {
        entity.ToTable("RetirementCategoryBudgets");
        entity.HasIndex(b => b.TransactionCategoryId).IsUnique();
        entity.Property(b => b.YearlyAmount).HasColumnType("decimal(18,2)");

        entity.HasOne(b => b.TransactionCategory)
            .WithMany()
            .HasForeignKey(b => b.TransactionCategoryId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}

internal sealed class RetirementExtraExpenseConfiguration : IEntityTypeConfiguration<RetirementExtraExpenseEntity>
{
    public void Configure(EntityTypeBuilder<RetirementExtraExpenseEntity> entity)
    {
        entity.ToTable("RetirementExtraExpenses");
        entity.Property(e => e.Name).HasMaxLength(200);
        entity.Property(e => e.YearlyAmount).HasColumnType("decimal(18,2)");

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(e => e.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
    }
}

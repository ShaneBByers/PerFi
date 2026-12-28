using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PerFi.Domain.Entities;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Configuration;

internal sealed class PaycheckConfiguration : IEntityTypeConfiguration<PaycheckEntity>
{
    public void Configure(EntityTypeBuilder<PaycheckEntity> entity)
    {
        entity.Property(paycheck => paycheck.GrossAmount)
            .HasColumnType("decimal(18,2)");

        entity.HasLookup<PaycheckEntity, PaycheckType>(nameof(PaycheckEntity.PaycheckTypeId));

        entity.HasIndex(paycheck => new { paycheck.UserId, paycheck.PayDate, paycheck.PaycheckTypeId })
            .IsUnique();

        entity.HasOne(paycheck => paycheck.User)
            .WithMany()
            .HasForeignKey(paycheck => paycheck.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();

        entity.HasMany(paycheck => paycheck.Contributions)
            .WithOne(contribution => contribution.Paycheck)
            .HasForeignKey(contribution => contribution.PaycheckId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}

internal sealed class PaycheckDeductionConfiguration : IEntityTypeConfiguration<PaycheckDeductionEntity>
{
    public void Configure(EntityTypeBuilder<PaycheckDeductionEntity> entity)
    {
        entity.ToTable("PaycheckDeductions");

        entity.Property(deduction => deduction.Amount)
            .HasColumnType("decimal(18,2)");

        entity.HasLookup<PaycheckDeductionEntity, DeductionType>(nameof(PaycheckDeductionEntity.DeductionTypeId));

        entity.HasIndex(deduction => new { deduction.PaycheckId, deduction.DeductionTypeId })
            .IsUnique();

        entity.HasOne(deduction => deduction.Paycheck)
            .WithMany(paycheck => paycheck.Deductions)
            .HasForeignKey(deduction => deduction.PaycheckId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();
    }
}

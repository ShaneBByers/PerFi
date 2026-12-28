using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PerFi.Domain.Entities;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Configuration;

internal sealed class RetirementAssumptionsConfiguration : IEntityTypeConfiguration<RetirementAssumptionsEntity>
{
    public void Configure(EntityTypeBuilder<RetirementAssumptionsEntity> entity)
    {
        entity.ToTable("RetirementAssumptions");
        entity.HasIndex(a => a.UserId).IsUnique();
        entity.Property(a => a.SocialSecurityAnnualAmount).HasColumnType("decimal(18,2)");
        entity.Property(a => a.WithdrawalRatePercentage).HasColumnType("decimal(18,4)");
        entity.Property(a => a.StockReturnPercentage).HasColumnType("decimal(18,4)");
        entity.Property(a => a.BondReturnPercentage).HasColumnType("decimal(18,4)");
        entity.Property(a => a.StateTaxPercentage).HasColumnType("decimal(18,4)");
        entity.Property(a => a.BracketToFillPercentage).HasColumnType("decimal(18,4)").HasDefaultValue(12m).ValueGeneratedNever();
        entity.Property(a => a.AssumedBasisPercentage).HasColumnType("decimal(18,4)").HasDefaultValue(60m).ValueGeneratedNever();
        entity.Property(a => a.FullMatchPercentage).HasColumnType("decimal(18,4)");
        entity.Property(a => a.YearlyMedicalAmount).HasColumnType("decimal(18,2)");
        entity.Property(a => a.RothConversionAmount).HasColumnType("decimal(18,2)");
        entity.Property(a => a.StockVolatilityPercentage).HasColumnType("decimal(18,4)").HasDefaultValue(17m).ValueGeneratedNever();
        entity.Property(a => a.BondVolatilityPercentage).HasColumnType("decimal(18,4)").HasDefaultValue(6m).ValueGeneratedNever();
        entity.HasLookup<RetirementAssumptionsEntity, FilingStatus>(nameof(RetirementAssumptionsEntity.FilingStatusId));
        entity.HasLookup<RetirementAssumptionsEntity, WithdrawalOrder>(nameof(RetirementAssumptionsEntity.WithdrawalOrderId));
        entity.HasLookup<RetirementAssumptionsEntity, RothConversionMode>(nameof(RetirementAssumptionsEntity.RothConversionModeId));

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
    }
}

internal sealed class RetirementScenarioConfiguration : IEntityTypeConfiguration<RetirementScenarioEntity>
{
    public void Configure(EntityTypeBuilder<RetirementScenarioEntity> entity)
    {
        entity.ToTable("RetirementScenarios");
        entity.Property(s => s.Name).HasMaxLength(200);
        entity.HasIndex(s => new { s.UserId, s.Name }).IsUnique();
        entity.Property(s => s.MonthlyAmount).HasColumnType("decimal(18,2)");
        entity.Property(s => s.Spending).HasColumnType("decimal(18,2)");
        entity.Property(s => s.StockReturnPercentage).HasColumnType("decimal(18,4)");
        entity.Property(s => s.BondReturnPercentage).HasColumnType("decimal(18,4)");

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
    }
}

internal sealed class AllocationStepConfiguration : IEntityTypeConfiguration<AllocationStepEntity>
{
    public void Configure(EntityTypeBuilder<AllocationStepEntity> entity)
    {
        entity.ToTable("AllocationSteps");
        entity.HasIndex(s => new { s.UserId, s.Age }).IsUnique();
        entity.Property(s => s.StockPercentage).HasColumnType("decimal(18,4)");

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(s => s.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
    }
}

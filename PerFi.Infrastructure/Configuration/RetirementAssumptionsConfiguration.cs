using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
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

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(a => a.UserId)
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

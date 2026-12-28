using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PerFi.Domain.Entities;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Configuration;

internal sealed class UserConfigurationConfiguration : IEntityTypeConfiguration<UserConfigurationEntity>
{
    public void Configure(EntityTypeBuilder<UserConfigurationEntity> entity)
    {
        entity.HasIndex(configuration => configuration.UserId)
            .IsUnique();

        entity.Property(configuration => configuration.ExpectedAnnualSalaryRaisePercentage)
            .HasColumnType("decimal(18,4)");
        entity.Property(configuration => configuration.ExpectedAnnualInflationPercentage)
            .HasColumnType("decimal(18,4)");
        entity.Property(configuration => configuration.YourSavingsRateGoalPercentage)
            .HasColumnType("decimal(18,4)");
        entity.Property(configuration => configuration.TotalSavingsRateGoalPercentage)
            .HasColumnType("decimal(18,4)");

        entity.HasLookup<UserConfigurationEntity, PayCycleType>(nameof(UserConfigurationEntity.PayCycleType));

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(configuration => configuration.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
    }
}
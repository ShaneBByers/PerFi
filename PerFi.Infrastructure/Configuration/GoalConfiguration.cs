using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PerFi.Domain.Entities;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Configuration;

internal sealed class GoalConfiguration : IEntityTypeConfiguration<GoalEntity>
{
    public void Configure(EntityTypeBuilder<GoalEntity> entity)
    {
        entity.Property(goal => goal.Name)
            .HasMaxLength(200);

        entity.Property(goal => goal.Measure)
            .HasColumnName("GoalMeasureId");

        entity.Property(goal => goal.TargetAmount)
            .HasColumnType("decimal(18,2)");

        entity.HasLookup<GoalEntity, GoalMeasure>(nameof(GoalEntity.Measure));

        entity.HasOne(goal => goal.Account)
            .WithMany()
            .HasForeignKey(goal => goal.AccountId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(goal => goal.UserId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();
    }
}

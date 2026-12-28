using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PerFi.Domain.Entities;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Configuration;

internal sealed class ContributionConfiguration : IEntityTypeConfiguration<ContributionEntity>
{
    public void Configure(EntityTypeBuilder<ContributionEntity> entity)
    {
        entity.Property(contribution => contribution.Amount)
            .HasColumnType("decimal(18,2)");

        entity.HasOne(contribution => contribution.Account)
            .WithMany(account => account.Contributions)
            .HasForeignKey(contribution => contribution.AccountId)
            .OnDelete(DeleteBehavior.Cascade)
            .IsRequired();

        entity.HasLookup<ContributionEntity, ContributionContributorType>(nameof(ContributionEntity.Contributor));
    }
}

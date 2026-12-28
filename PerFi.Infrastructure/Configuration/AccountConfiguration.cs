using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PerFi.Domain.Entities;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Configuration;

internal sealed class AccountConfiguration : IEntityTypeConfiguration<AccountEntity>
{
    public void Configure(EntityTypeBuilder<AccountEntity> entity)
    {
        entity.Property(account => account.Name)
            .HasMaxLength(200);

        entity.Property(account => account.ExpectedAnnualGrowthPercentage)
            .HasColumnType("decimal(18,4)");

        entity.Property(account => account.Kind)
            .HasColumnName("AccountKindId");

        entity.HasLookup<AccountEntity, AccountKind>(nameof(AccountEntity.Kind));

        entity.Property(account => account.TaxTreatment)
            .HasColumnName("TaxTreatmentId");

        entity.HasLookup<AccountEntity, TaxTreatment>(nameof(AccountEntity.TaxTreatment));

        entity.HasOne(account => account.Institution)
            .WithMany(institution => institution.Accounts)
            .HasForeignKey(account => account.InstitutionId)
            .OnDelete(DeleteBehavior.Restrict)
            .IsRequired();

    }
}

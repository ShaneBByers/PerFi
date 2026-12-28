using Microsoft.EntityFrameworkCore;
using PerFi.Domain.Entities;
using PerFi.Infrastructure.Entities;

namespace PerFi.Infrastructure.Configuration;

internal static class LookupConfiguration
{
    public static void ApplyLookups(this ModelBuilder modelBuilder)
    {
        modelBuilder.Lookup<ContributionContributorType>("ContributorTypes");
        modelBuilder.Lookup<PayCycleType>("PayCycleTypes");
        modelBuilder.Lookup<TaxTreatment>("TaxTreatments");
        modelBuilder.Lookup<GoalMeasure>("GoalMeasures");
        modelBuilder.Lookup<PaycheckType>("PaycheckTypes");
        modelBuilder.Lookup<DeductionType>("DeductionTypes");
        modelBuilder.Lookup<FilingStatus>("FilingStatuses");
        modelBuilder.Lookup<WithdrawalOrder>("WithdrawalOrders");
        modelBuilder.Lookup<RothConversionMode>("RothConversionModes");
        modelBuilder.Lookup<AccountKind>("AccountKinds", kind => kind switch
        {
            AccountKind.Plan401k => "401k",
            _ => kind.ToString()
        });
    }

    private static void Lookup<TEnum>(this ModelBuilder modelBuilder, string table, Func<TEnum, string>? name = null)
        where TEnum : struct, Enum
        => modelBuilder.Entity<LookupEntity<TEnum>>(entity =>
        {
            entity.ToTable(table);
            entity.Property(lookup => lookup.Id).ValueGeneratedNever();
            entity.Property(lookup => lookup.Name).HasMaxLength(50);
            entity.HasIndex(lookup => lookup.Name).IsUnique();
            entity.HasData(Enum.GetValues<TEnum>()
                .Select(value => new LookupEntity<TEnum> { Id = value, Name = name?.Invoke(value) ?? value.ToString() }));
        });

    public static void HasLookup<TEntity, TEnum>(this Microsoft.EntityFrameworkCore.Metadata.Builders.EntityTypeBuilder<TEntity> entity, string property)
        where TEntity : class
        where TEnum : struct, Enum
        => entity.HasOne<LookupEntity<TEnum>>()
            .WithMany()
            .HasForeignKey(property)
            .OnDelete(DeleteBehavior.Restrict);
}

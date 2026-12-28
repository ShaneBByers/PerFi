namespace PerFi.Infrastructure.Entities;

// One row per enum value, so the database enforces valid values. Seeded from the enum.
public class LookupEntity<TEnum> where TEnum : struct, Enum
{
    public TEnum Id { get; set; }
    public required string Name { get; set; }
}

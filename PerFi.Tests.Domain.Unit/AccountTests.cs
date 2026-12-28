using PerFi.Domain.Entities;
using Xunit;

namespace PerFi.Tests.Domain.Unit;

public class AccountTests
{
    [Fact]
    public void CreatingAccount_WithWhitespaceName_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => new Account("   ", AccountKind.Checking));
    }

    [Fact]
    public void CreatingAccount_WithUndefinedKind_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new Account("Checking", (AccountKind)99));
    }

    [Fact]
    public void CreatingAccount_TrimsName()
    {
        var account = new Account("  Checking  ", AccountKind.Checking);

        Assert.Equal("Checking", account.Name);
    }

    [Fact]
    public void CreatingAccount_WithIdOverload_SetsIdAndInstitutionId()
    {
        var account = new Account(42, "Checking", AccountKind.Checking, 7);

        Assert.Equal(42, account.Id);
        Assert.Equal(7, account.InstitutionId);
        Assert.Equal(AccountKind.Checking, account.Kind);
    }
}

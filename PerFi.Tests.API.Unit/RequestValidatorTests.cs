using PerFi.API.Requests;
using PerFi.API.Validation;
using PerFi.Domain.Entities.Insights;
using Xunit;

namespace PerFi.Tests.API.Unit;

public class RequestValidatorTests
{
    [Fact]
    public void ValidateCreateAccountRequest_WithMissingName_ReturnsError()
    {
        var errors = RequestValidator.ValidateCreateAccountRequest("   ", 1, 1, 0m);

        Assert.True(errors.ContainsKey("accountName"));
    }

    [Fact]
    public void ValidateCreateAccountRequest_WithNonPositiveInstitutionId_ReturnsError()
    {
        var errors = RequestValidator.ValidateCreateAccountRequest("Checking", 0, 1, 0m);

        Assert.True(errors.ContainsKey("institutionId"));
    }

    [Fact]
    public void ValidateCreateAccountRequest_WithNonPositiveAccountTypeId_ReturnsError()
    {
        var errors = RequestValidator.ValidateCreateAccountRequest("Checking", 1, 0, 0m);

        Assert.True(errors.ContainsKey("accountTypeId"));
    }

    [Fact]
    public void ValidateCreateAccountRequest_WithValidInput_ReturnsNoErrors()
    {
        var errors = RequestValidator.ValidateCreateAccountRequest("Checking", 1, 1, 0m);

        Assert.Empty(errors);
    }

    [Fact]
    public void ValidateUpdateAccountRequest_WithMissingName_ReturnsError()
    {
        var errors = RequestValidator.ValidateUpdateAccountRequest(null, 1, 1, 0m);

        Assert.True(errors.ContainsKey("accountName"));
    }

    [Fact]
    public void ValidateCreateInstitutionRequest_WithMissingName_ReturnsError()
    {
        var errors = RequestValidator.ValidateCreateInstitutionRequest("   ");

        Assert.True(errors.ContainsKey("institutionName"));
    }

    [Fact]
    public void ValidateUpdateInstitutionRequest_WithValidName_ReturnsNoErrors()
    {
        var errors = RequestValidator.ValidateUpdateInstitutionRequest("First Bank");

        Assert.Empty(errors);
    }

    [Fact]
    public void ValidateCreateAccountTypeRequest_WithMissingName_ReturnsError()
    {
        var errors = RequestValidator.ValidateCreateAccountTypeRequest("   ", 1);

        Assert.True(errors.ContainsKey("name"));
    }

    [Fact]
    public void ValidateCreateAccountTypeRequest_WithNonPositiveGroupId_ReturnsError()
    {
        var errors = RequestValidator.ValidateCreateAccountTypeRequest("Checking", 0);

        Assert.True(errors.ContainsKey("accountTypeGroupId"));
    }

    [Fact]
    public void ValidateUpdateAccountTypeRequest_WithValidInput_ReturnsNoErrors()
    {
        var errors = RequestValidator.ValidateUpdateAccountTypeRequest("Checking", 1);

        Assert.Empty(errors);
    }

    [Fact]
    public void ValidateCreateAccountTypeGroupRequest_WithMissingName_ReturnsError()
    {
        var errors = RequestValidator.ValidateCreateAccountTypeGroupRequest(null);

        Assert.True(errors.ContainsKey("name"));
    }

    [Fact]
    public void ValidateUpdateAccountTypeGroupRequest_WithValidName_ReturnsNoErrors()
    {
        var errors = RequestValidator.ValidateUpdateAccountTypeGroupRequest("Assets");

        Assert.Empty(errors);
    }

    [Fact]
    public void ValidateCreateFinanceSnapshotRequest_WithDefaultDate_ReturnsError()
    {
        var errors = RequestValidator.ValidateCreateFinanceSnapshotRequest(default, new Dictionary<int, decimal> { [1] = 10m });

        Assert.True(errors.ContainsKey("snapshotDate"));
    }

    [Fact]
    public void ValidateCreateFinanceSnapshotRequest_WithNullBalanceMap_ReturnsError()
    {
        var errors = RequestValidator.ValidateCreateFinanceSnapshotRequest(new DateOnly(2026, 1, 1), null);

        Assert.True(errors.ContainsKey("accountIdToBalanceMap"));
    }

    [Fact]
    public void ValidateCreateFinanceSnapshotRequest_WithNonPositiveAccountId_ReturnsError()
    {
        var errors = RequestValidator.ValidateCreateFinanceSnapshotRequest(new DateOnly(2026, 1, 1), new Dictionary<int, decimal> { [0] = 10m });

        Assert.True(errors.ContainsKey("accountIdToBalanceMap"));
    }

    [Fact]
    public void ValidateUpdateFinanceSnapshotRequest_WithValidInput_ReturnsNoErrors()
    {
        var errors = RequestValidator.ValidateUpdateFinanceSnapshotRequest(new DateOnly(2026, 1, 1), new Dictionary<int, decimal> { [1] = 10m });

        Assert.Empty(errors);
    }

    [Fact]
    public void ValidateBulkUpdateFinanceSnapshotCellsRequest_WithNullUpdates_ReturnsError()
    {
        var errors = RequestValidator.ValidateBulkUpdateFinanceSnapshotCellsRequest(null);

        Assert.True(errors.ContainsKey("updates"));
    }

    [Fact]
    public void ValidateBulkUpdateFinanceSnapshotCellsRequest_WithEmptyUpdates_ReturnsError()
    {
        var errors = RequestValidator.ValidateBulkUpdateFinanceSnapshotCellsRequest([]);

        Assert.True(errors.ContainsKey("updates"));
    }

    [Fact]
    public void ValidateBulkUpdateFinanceSnapshotCellsRequest_WithNonPositiveSnapshotId_ReturnsError()
    {
        var errors = RequestValidator.ValidateBulkUpdateFinanceSnapshotCellsRequest([new SnapshotCellUpdateRequest(0, 1, 10m)]);

        Assert.True(errors.ContainsKey("updates"));
    }

    [Fact]
    public void ValidateBulkUpdateFinanceSnapshotCellsRequest_WithNonPositiveAccountId_ReturnsError()
    {
        var errors = RequestValidator.ValidateBulkUpdateFinanceSnapshotCellsRequest([new SnapshotCellUpdateRequest(1, 0, 10m)]);

        Assert.True(errors.ContainsKey("updates"));
    }

    [Fact]
    public void ValidateBulkUpdateFinanceSnapshotCellsRequest_WithValidInput_ReturnsNoErrors()
    {
        var errors = RequestValidator.ValidateBulkUpdateFinanceSnapshotCellsRequest([new SnapshotCellUpdateRequest(1, 1, 10m)]);

        Assert.Empty(errors);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("ytd", true)]
    [InlineData("all", true)]
    [InlineData("13", true)]
    [InlineData("0", false)]
    [InlineData("-1", false)]
    [InlineData("month", false)]
    public void ValidateRange_AcceptsYtdAllOrAnEntryCount(string? range, bool valid)
    {
        var errors = RequestValidator.ValidateRange(range, out _);

        Assert.Equal(valid, errors.Count == 0);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(1900, true)]
    [InlineData(2200, true)]
    [InlineData(1899, false)]
    [InlineData(2201, false)]
    public void ValidateYear_LimitsTheYear(int? year, bool valid)
    {
        var errors = RequestValidator.ValidateYear(year);

        Assert.Equal(valid, errors.Count == 0);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("2026-12", true)]
    [InlineData("2026-13", false)]
    [InlineData("12/2026", false)]
    [InlineData("0001-01", false)]
    public void ValidateMonth_RequiresYearAndMonth(string? month, bool valid)
    {
        var errors = RequestValidator.ValidateMonth(month, out _);

        Assert.Equal(valid, errors.Count == 0);
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData("networth", true)]
    [InlineData("0", false)]
    [InlineData("99", false)]
    [InlineData("bitcoin", false)]
    public void ValidateSeries_AcceptsNamesOnly(string? series, bool valid)
    {
        var errors = RequestValidator.ValidateSeries(series, out _);

        Assert.Equal(valid, errors.Count == 0);
    }

    [Theory]
    [InlineData(null, DraftSource.LastEntry, true)]
    [InlineData("last", DraftSource.LastEntry, true)]
    [InlineData("PLAN", DraftSource.Plan, true)]
    [InlineData("other", DraftSource.LastEntry, false)]
    public void ValidateDraftSource_ReadsTheSource(string? source, DraftSource expected, bool valid)
    {
        var errors = RequestValidator.ValidateDraftSource(source, out var draftSource);

        Assert.Equal(valid, errors.Count == 0);
        Assert.Equal(expected, draftSource);
    }
}

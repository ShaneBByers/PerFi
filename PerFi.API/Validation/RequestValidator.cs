using System.Globalization;
using PerFi.Domain.Entities;
using PerFi.Domain.Entities.Insights;

namespace PerFi.API.Validation;

public static class RequestValidator
{
    public static IReadOnlyDictionary<string, string[]> ValidateRange(string? range, out EntryRange entryRange)
    {
        var errors = new Dictionary<string, string[]>();

        if (!EntryRange.TryParse(range, out entryRange))
            errors[nameof(range)] = ["Range must be 'ytd', 'all' or a number of entries above zero."];

        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> ValidateYear(int? year)
    {
        var errors = new Dictionary<string, string[]>();

        if (year is < 1900 or > 2200)
            errors[nameof(year)] = ["Year must be between 1900 and 2200."];

        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> ValidateMonth(string? month, out DateOnly? firstOfMonth)
    {
        var errors = new Dictionary<string, string[]>();
        firstOfMonth = null;

        if (string.IsNullOrEmpty(month))
            return errors;

        if (DateOnly.TryParseExact(month, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed) && parsed.Year >= 1900)
            firstOfMonth = parsed;
        else
            errors[nameof(month)] = ["Month must look like 2026-12."];

        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> ValidateSeries(string? series, out GoalMeasure milestoneSeries)
    {
        var errors = new Dictionary<string, string[]>();
        milestoneSeries = GoalMeasure.NetWorth;

        if (!string.IsNullOrEmpty(series)
            && !(Enum.TryParse(series, ignoreCase: true, out milestoneSeries) && MilestoneSeries.Contains(milestoneSeries) && !int.TryParse(series, out _)))
        {
            errors[nameof(series)] = [$"Series must be one of: {string.Join(", ", MilestoneSeries)}."];
        }

        return errors;
    }

    private static readonly GoalMeasure[] MilestoneSeries =
        [GoalMeasure.NetWorth, GoalMeasure.AllInvestments, GoalMeasure.RetirementAccounts];

    public static IReadOnlyDictionary<string, string[]> ValidateDraftSource(string? source, out DraftSource draftSource)
    {
        var errors = new Dictionary<string, string[]>();
        draftSource = DraftSource.LastEntry;

        if (string.Equals(source, "plan", StringComparison.OrdinalIgnoreCase))
            draftSource = DraftSource.Plan;
        else if (!string.IsNullOrEmpty(source) && !string.Equals(source, "last", StringComparison.OrdinalIgnoreCase))
            errors[nameof(source)] = ["Source must be 'last' or 'plan'."];

        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> ValidateCreateAccountRequest(string? accountName, int institutionId, AccountKind kind, TaxTreatment? taxTreatment = null)
    {
        return ValidateAccountFields(accountName, institutionId, kind, taxTreatment);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateUpdateAccountRequest(string? accountName, int institutionId, AccountKind kind, TaxTreatment? taxTreatment = null)
    {
        return ValidateAccountFields(accountName, institutionId, kind, taxTreatment);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateCreateInstitutionRequest(string? institutionName)
    {
        return ValidateInstitutionName(institutionName);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateUpdateInstitutionRequest(string? institutionName)
    {
        return ValidateInstitutionName(institutionName);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateCreateTransactionCategoryGroupRequest(string? name)
    {
        return ValidateTransactionCategoryGroupName(name);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateUpdateTransactionCategoryGroupRequest(string? name)
    {
        return ValidateTransactionCategoryGroupName(name);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateCreateContributionRequest(DateOnly date, decimal amount, ContributionContributorType contributor, int accountId)
    {
        return ValidateContributionFields(date, amount, contributor, accountId);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateUpdateContributionRequest(DateOnly date, decimal amount, ContributionContributorType contributor, int accountId)
    {
        return ValidateContributionFields(date, amount, contributor, accountId);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateCreateTransactionCategoryRequest(string? name, int transactionCategoryGroupId)
    {
        return ValidateTransactionCategoryFields(name, transactionCategoryGroupId);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateUpdateTransactionCategoryRequest(string? name, int transactionCategoryGroupId)
    {
        return ValidateTransactionCategoryFields(name, transactionCategoryGroupId);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateCreateTransactionRequest(DateOnly date, string? counterpartyName, decimal amount, int transactionCategoryId, int accountId)
    {
        return ValidateTransactionFields(date, counterpartyName, amount, transactionCategoryId, accountId);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateUpdateTransactionRequest(DateOnly date, string? counterpartyName, decimal amount, int transactionCategoryId, int accountId)
    {
        return ValidateTransactionFields(date, counterpartyName, amount, transactionCategoryId, accountId);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateCreateFinanceSnapshotRequest(DateOnly snapshotDate, IReadOnlyDictionary<int, decimal>? accountIdToBalanceMap)
    {
        return ValidateSnapshotFields(snapshotDate, accountIdToBalanceMap);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateUpdateFinanceSnapshotRequest(DateOnly snapshotDate, IReadOnlyDictionary<int, decimal>? accountIdToBalanceMap)
    {
        return ValidateSnapshotFields(snapshotDate, accountIdToBalanceMap);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateCreateSalaryProgressionRequest(DateOnly effectiveDate, decimal annualSalary)
    {
        return ValidateSalaryProgressionFields(effectiveDate, annualSalary);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateUpdateSalaryProgressionRequest(DateOnly effectiveDate, decimal annualSalary)
    {
        return ValidateSalaryProgressionFields(effectiveDate, annualSalary);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateCreateAccountContributionPlanRequest(Requests.CreateAccountContributionPlanRequest request)
    {
        return ValidateAccountContributionPlanFields(
            request.ContributorType,
            request.EffectiveDate,
            request.DollarAmountPerPayCycle,
            request.DollarAmountPerPayCycleAnnualIncrease,
            request.DollarAmountAnnual,
            request.DollarAmountAnnualIncrease,
            request.PercentagePerPayCycle,
            request.PercentagePerPayCycleAnnualIncrease,
            request.PercentageAnnual,
            request.PercentageAnnualIncrease);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateUpdateAccountContributionPlanRequest(Requests.UpdateAccountContributionPlanRequest request)
    {
        return ValidateAccountContributionPlanFields(
            request.ContributorType,
            request.EffectiveDate,
            request.DollarAmountPerPayCycle,
            request.DollarAmountPerPayCycleAnnualIncrease,
            request.DollarAmountAnnual,
            request.DollarAmountAnnualIncrease,
            request.PercentagePerPayCycle,
            request.PercentagePerPayCycleAnnualIncrease,
            request.PercentageAnnual,
            request.PercentageAnnualIncrease);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateCreateUserConfigurationRequest(Requests.CreateUserConfigurationRequest request)
    {
        return WithSavingsGoals(ValidateUserConfigurationFields(
            request.BirthDate,
            request.PayCycleType,
            request.ReferencePayDate,
            request.ExpectedAnnualSalaryRaisePercentage,
            request.ExpectedAnnualInflationPercentage,
            request.RetirementAge), request.YourSavingsRateGoalPercentage, request.TotalSavingsRateGoalPercentage);
    }

    public static IReadOnlyDictionary<string, string[]> ValidateUpdateUserConfigurationRequest(Requests.UpdateUserConfigurationRequest request)
    {
        return WithSavingsGoals(ValidateUserConfigurationFields(
            request.BirthDate,
            request.PayCycleType,
            request.ReferencePayDate,
            request.ExpectedAnnualSalaryRaisePercentage,
            request.ExpectedAnnualInflationPercentage,
            request.RetirementAge), request.YourSavingsRateGoalPercentage, request.TotalSavingsRateGoalPercentage);
    }

    private static IReadOnlyDictionary<string, string[]> WithSavingsGoals(
        IReadOnlyDictionary<string, string[]> fieldErrors, decimal? you, decimal? total)
    {
        var errors = new Dictionary<string, string[]>(fieldErrors);
        if (you is < 0 or > 100)
            errors["yourSavingsRateGoalPercentage"] = ["Savings rate goal must be from 0 to 100."];
        if (total is < 0 or > 100)
            errors["totalSavingsRateGoalPercentage"] = ["Savings rate goal must be from 0 to 100."];
        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> ValidateBulkUpdateFinanceSnapshotCellsRequest(IReadOnlyList<Requests.SnapshotCellUpdateRequest>? updates)
    {
        var errors = new Dictionary<string, string[]>();

        if (updates is null || updates.Count == 0)
        {
            errors[nameof(updates)] = ["At least one cell update is required."];
            return errors;
        }

        if (updates.Any(update => update.SnapshotId <= 0))
            errors[nameof(updates)] = ["All snapshot IDs must be greater than zero."];

        if (updates.Any(update => update.AccountId <= 0))
            errors[nameof(updates)] = ["All account IDs must be greater than zero."];

        return errors;
    }

    private static IReadOnlyDictionary<string, string[]> ValidateAccountFields(string? accountName, int institutionId, AccountKind kind, TaxTreatment? taxTreatment)
    {
        var errors = new Dictionary<string, string[]>();

        if (taxTreatment is { } treatment && !Enum.IsDefined(treatment))
            errors[nameof(taxTreatment)] = ["Tax treatment is not valid."];

        if (string.IsNullOrWhiteSpace(accountName))
            errors[nameof(accountName)] = ["Account name is required."];

        if (institutionId <= 0)
            errors[nameof(institutionId)] = ["Institution ID must be greater than zero."];

        if (!Enum.IsDefined(kind))
            errors[nameof(kind)] = ["Account kind is not valid."];

        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> ValidateGoal(Requests.SaveGoalRequest request)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 200)
            errors[nameof(request.Name)] = ["Name is required, up to 200 characters."];

        if (!Enum.IsDefined(request.Measure))
            errors[nameof(request.Measure)] = ["Measure is not valid."];

        // A debt payoff target is what is still owed, so 0 means paid off.
        if (request.TargetAmount < 0 || (request.TargetAmount == 0 && request.Measure != GoalMeasure.DebtPayoff))
            errors[nameof(request.TargetAmount)] = ["Target amount must be greater than zero."];

        if (Goal.IsAboutOneAccount(request.Measure) && request.AccountId is not > 0)
            errors[nameof(request.AccountId)] = ["Choose an account."];

        return errors;
    }

    public static IReadOnlyDictionary<string, string[]> ValidateWhatIf(Application.Services.Retirement.WhatIf request)
    {
        var errors = new Dictionary<string, string[]>();

        if (request.RetireAge is < 30 or > 90)
            errors[nameof(request.RetireAge)] = ["Retire age must be from 30 to 90."];
        if (request.StopAge is < 0 or > 90)
            errors[nameof(request.StopAge)] = ["Stop age must be from 0 to 90."];
        if (request.MonthlyAmount is < 0 or > 1_000_000)
            errors[nameof(request.MonthlyAmount)] = ["Monthly amount must be from 0 to 1,000,000."];
        if (request.Spending is < 0 or > 10_000_000)
            errors[nameof(request.Spending)] = ["Spending must be from 0 to 10,000,000."];
        if (request.StockReturn is < -10 or > 30)
            errors[nameof(request.StockReturn)] = ["Stock return must be from -10% to 30%."];
        if (request.BondReturn is < -10 or > 30)
            errors[nameof(request.BondReturn)] = ["Bond return must be from -10% to 30%."];

        return errors;
    }

    private static IReadOnlyDictionary<string, string[]> ValidateInstitutionName(string? institutionName)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(institutionName))
            errors[nameof(institutionName)] = ["Institution name is required."];

        return errors;
    }

    private static IReadOnlyDictionary<string, string[]> ValidateTransactionCategoryGroupName(string? name)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(name))
            errors[nameof(name)] = ["Transaction category group name is required."];

        return errors;
    }

    private static IReadOnlyDictionary<string, string[]> ValidateContributionFields(DateOnly date, decimal amount, ContributionContributorType contributor, int accountId)
    {
        var errors = new Dictionary<string, string[]>();

        if (date == default)
            errors[nameof(date)] = ["Contribution date is required."];

        if (amount == 0)
            errors[nameof(amount)] = ["Contribution amount is required."];

        if (!Enum.IsDefined(contributor))
            errors[nameof(contributor)] = ["Contributor must be a valid contribution contributor type."];

        if (accountId <= 0)
            errors[nameof(accountId)] = ["Account ID must be greater than zero."];

        return errors;
    }

    private static IReadOnlyDictionary<string, string[]> ValidateTransactionCategoryFields(string? name, int transactionCategoryGroupId)
    {
        var errors = new Dictionary<string, string[]>();

        if (string.IsNullOrWhiteSpace(name))
            errors[nameof(name)] = ["Transaction category name is required."];

        if (transactionCategoryGroupId <= 0)
            errors[nameof(transactionCategoryGroupId)] = ["Transaction category group ID must be greater than zero."];

        return errors;
    }

    private static IReadOnlyDictionary<string, string[]> ValidateSalaryProgressionFields(DateOnly effectiveDate, decimal annualSalary)
    {
        var errors = new Dictionary<string, string[]>();

        if (effectiveDate == default)
            errors[nameof(effectiveDate)] = ["Effective date is required."];

        if (annualSalary < 0)
            errors[nameof(annualSalary)] = ["Annual salary cannot be negative."];

        return errors;
    }

    private static IReadOnlyDictionary<string, string[]> ValidateAccountContributionPlanFields(
        ContributionContributorType contributorType,
        DateOnly effectiveDate,
        decimal dollarAmountPerPayCycle,
        decimal dollarAmountPerPayCycleAnnualIncrease,
        decimal dollarAmountAnnual,
        decimal dollarAmountAnnualIncrease,
        decimal percentagePerPayCycle,
        decimal percentagePerPayCycleAnnualIncrease,
        decimal percentageAnnual,
        decimal percentageAnnualIncrease)
    {
        var errors = new Dictionary<string, string[]>();

        if (!Enum.IsDefined(contributorType))
            errors[nameof(contributorType)] = ["Contributor type must be a valid contribution contributor type."];

        if (effectiveDate == default)
            errors[nameof(effectiveDate)] = ["Effective date is required."];

        if (dollarAmountPerPayCycle < 0)
            errors[nameof(dollarAmountPerPayCycle)] = ["Dollar amount per pay cycle cannot be negative."];

        if (dollarAmountPerPayCycleAnnualIncrease < 0)
            errors[nameof(dollarAmountPerPayCycleAnnualIncrease)] = ["Dollar amount per pay cycle annual increase cannot be negative."];

        if (dollarAmountAnnual < 0)
            errors[nameof(dollarAmountAnnual)] = ["Dollar amount annual cannot be negative."];

        if (dollarAmountAnnualIncrease < 0)
            errors[nameof(dollarAmountAnnualIncrease)] = ["Dollar amount annual increase cannot be negative."];

        if (percentagePerPayCycle < 0)
            errors[nameof(percentagePerPayCycle)] = ["Percentage per pay cycle cannot be negative."];

        if (percentagePerPayCycleAnnualIncrease < 0)
            errors[nameof(percentagePerPayCycleAnnualIncrease)] = ["Percentage per pay cycle annual increase cannot be negative."];

        if (percentageAnnual < 0)
            errors[nameof(percentageAnnual)] = ["Percentage annual cannot be negative."];

        if (percentageAnnualIncrease < 0)
            errors[nameof(percentageAnnualIncrease)] = ["Percentage annual increase cannot be negative."];

        return errors;
    }

    private static IReadOnlyDictionary<string, string[]> ValidateUserConfigurationFields(
        DateOnly birthDate,
        PayCycleType payCycleType,
        DateOnly referencePayDate,
        decimal expectedAnnualSalaryRaisePercentage,
        decimal expectedAnnualInflationPercentage,
        int retirementAge)
    {
        var errors = new Dictionary<string, string[]>();

        if (birthDate == default)
            errors[nameof(birthDate)] = ["Birth date is required."];

        if (!Enum.IsDefined(payCycleType))
            errors[nameof(payCycleType)] = ["Pay cycle type must be a valid pay cycle type."];

        if (referencePayDate == default)
            errors[nameof(referencePayDate)] = ["Reference pay date is required."];

        if (expectedAnnualSalaryRaisePercentage is < -50 or > 100)
            errors[nameof(expectedAnnualSalaryRaisePercentage)] = ["Expected annual salary raise percentage must be between -50 and 100."];

        if (expectedAnnualInflationPercentage is < -50 or > 100)
            errors[nameof(expectedAnnualInflationPercentage)] = ["Expected annual inflation percentage must be between -50 and 100."];

        if (retirementAge is < 1 or > 120)
            errors[nameof(retirementAge)] = ["Retirement age must be between 1 and 120."];

        return errors;
    }

    private static IReadOnlyDictionary<string, string[]> ValidateTransactionFields(DateOnly date, string? counterpartyName, decimal amount, int transactionCategoryId, int accountId)
    {
        var errors = new Dictionary<string, string[]>();

        if (date == default)
            errors[nameof(date)] = ["Transaction date is required."];

        if (string.IsNullOrWhiteSpace(counterpartyName))
            errors[nameof(counterpartyName)] = ["Counterparty name is required."];

        if (amount == 0)
            errors[nameof(amount)] = ["Transaction amount is required."];

        if (transactionCategoryId <= 0)
            errors[nameof(transactionCategoryId)] = ["Transaction category ID must be greater than zero."];

        if (accountId <= 0)
            errors[nameof(accountId)] = ["Account ID must be greater than zero."];

        return errors;
    }

    private static IReadOnlyDictionary<string, string[]> ValidateSnapshotFields(DateOnly snapshotDate, IReadOnlyDictionary<int, decimal>? accountIdToBalanceMap)
    {
        var errors = new Dictionary<string, string[]>();

        if (snapshotDate == default)
            errors[nameof(snapshotDate)] = ["Snapshot date is required."];

        if (accountIdToBalanceMap is null || accountIdToBalanceMap.Count == 0)
            errors[nameof(accountIdToBalanceMap)] = ["At least one account balance mapping is required."];

        if (accountIdToBalanceMap is not null)
        {
            var hasInvalidAccountId = accountIdToBalanceMap.Keys.Any(k => k <= 0);
            if (hasInvalidAccountId)
                errors[nameof(accountIdToBalanceMap)] = ["All account IDs must be greater than zero."];
        }

        return errors;
    }
}

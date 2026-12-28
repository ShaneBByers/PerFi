namespace PerFi.API.Requests;

public sealed record PlanPreviewRequest(int AccountId, CreateAccountContributionPlanRequest Plan);

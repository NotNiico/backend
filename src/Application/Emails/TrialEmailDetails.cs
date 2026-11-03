namespace Application.Emails;

public sealed record TrialEmailDetails(
    string OrganizationName,
    string NextPlanName,
    string NextPlanPriceText,
    string DateText,
    string LostFeaturesText,
    string ExceededLimitsText,
    string SupportEmail,
    string Link);

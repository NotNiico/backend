namespace Application.Emails;

public sealed record PayoutEmailDetails(
    string OrganizationName,
    string PeriodText,
    string AmountText,
    string MaskedNumber,
    string Institution,
    string HolderName,
    string TransferId,
    string Link);

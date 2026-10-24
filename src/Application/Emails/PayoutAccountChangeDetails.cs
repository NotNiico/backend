namespace Application.Emails;

public sealed record PayoutAccountChangeDetails(
    string OrganizationName,
    string ChangedByName,
    string ChangedAtText,
    string MaskedNumber,
    string Institution,
    string HolderName,
    string Link);

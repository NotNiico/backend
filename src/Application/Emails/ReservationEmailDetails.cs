namespace Application.Emails;

public sealed record ReservationEmailDetails(
    string SpaceName,
    string OrganizationName,
    string? Address,
    string DayText,
    string TimeText,
    string AmountText,
    string? OperationId,
    string Link);

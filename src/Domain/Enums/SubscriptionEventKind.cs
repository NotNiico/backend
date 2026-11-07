namespace Domain.Enums;

public enum SubscriptionEventKind
{
    Created = 1,
    PlanChanged = 2,
    PlanScheduled = 3,
    TrialExtended = 4,
    TrialEndingNotified = 5,
    Renewed = 6,
    PaymentFailed = 7,
    Suspended = 8,
    Reactivated = 9,
    Cancelled = 10
}

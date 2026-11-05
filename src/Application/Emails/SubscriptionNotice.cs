namespace Application.Emails;

public sealed record SubscriptionNotice(
    string Subject,
    string Title,
    IReadOnlyList<string> Paragraphs,
    string ButtonLabel,
    string Link);

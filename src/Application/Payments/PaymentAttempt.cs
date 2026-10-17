namespace Application.Payments;

using Domain.Entities;

public sealed record PaymentAttempt(
    bool Approved,
    string StatusDetail,
    string? Message,
    Reservation Reservation,
    Payment Payment);

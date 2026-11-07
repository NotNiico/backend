namespace Infrastructure.Services;

using Application.Interfaces;
using Application.Payments;
using Application.Time;
using Domain.Entities;
using Domain.Enums;
using Infrastructure.Payments;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

public class CoworkingBookingService : ICoworkingBookingService
{
    private readonly IReservationRepository _reservations;
    private readonly IPaymentRepository _payments;
    private readonly ISpaceRepository _spaces;
    private readonly IOrganizationRepository _orgs;
    private readonly IApprovalRepository _approvals;
    private readonly ICheckinRepository _checkins;
    private readonly IPaymentGateway _gateway;
    private readonly IReservationNotifier _notifier;
    private readonly ISubscriptionService _subscriptions;
    private readonly TimeProvider _clock;
    private readonly IConfiguration _config;
    private readonly ILogger<CoworkingBookingService> _logger;

    public CoworkingBookingService(
        IReservationRepository reservations,
        IPaymentRepository payments,
        ISpaceRepository spaces,
        IOrganizationRepository orgs,
        IApprovalRepository approvals,
        ICheckinRepository checkins,
        IPaymentGateway gateway,
        IReservationNotifier notifier,
        ISubscriptionService subscriptions,
        TimeProvider clock,
        IConfiguration config,
        ILogger<CoworkingBookingService> logger)
    {
        _reservations = reservations;
        _payments = payments;
        _spaces = spaces;
        _orgs = orgs;
        _approvals = approvals;
        _checkins = checkins;
        _gateway = gateway;
        _notifier = notifier;
        _subscriptions = subscriptions;
        _clock = clock;
        _config = config;
        _logger = logger;
    }

    public async Task<PaymentAttempt> PayAsync(Reservation reservation, CardInput card)
    {
        var now = _clock.UtcNow();
        var payment = await _payments.GetByReservationIdAsync(reservation.Id)
            ?? throw new InvalidOperationException("La reserva no tiene un pago asociado.");

        EnsurePayable(reservation, payment, now);

        var result = await _gateway.ChargeAsync(payment.Amount, payment.Currency, card);

        if (!result.Approved)
        {
            await _payments.MarkRejectedAsync(reservation.Id, result.StatusDetail, card);
            var rejected = (await _payments.GetByReservationIdAsync(reservation.Id))!;
            return new PaymentAttempt(false, result.StatusDetail, result.Message, reservation, rejected);
        }

        var fee = await CalculateFeeAsync(reservation.OrganizationId, payment.Amount);

        var entries = LedgerPostings.ForSale(payment, fee, now);

        if (!await _payments.MarkApprovedAsync(reservation.Id, result.ProviderPaymentId, result.StatusDetail, card, now, fee, entries))
            throw new InvalidOperationException("La reserva ya está pagada.");

        await ConfirmPaidReservationAsync(reservation);

        var (updated, paid) = await ReloadAsync(reservation.Id, reservation.OrganizationId);
        await _notifier.PaymentApprovedAsync(updated, paid!);

        return new PaymentAttempt(true, result.StatusDetail, null, updated, paid!);
    }

    public async Task ApproveAsync(Approval approval, int approverId, string? comments)
    {
        await _approvals.DecideAsync(approval.Id, approverId, "Approved", comments);
        await ConfirmAsync(approval.ReservationId, approval.OrganizationId);

        var (reservation, payment) = await ReloadAsync(approval.ReservationId, approval.OrganizationId);
        if (payment != null)
            await _notifier.ApprovedAsync(reservation, payment);
    }

    public async Task RejectAsync(Approval approval, int approverId, string? comments)
    {
        await _approvals.DecideAsync(approval.Id, approverId, "Rejected", comments);
        await _reservations.UpdateStatusAsync(approval.ReservationId, "Rejected", approval.OrganizationId);

        var payment = await _payments.GetByReservationIdAsync(approval.ReservationId);
        if (payment is { Status: PaymentStatus.Approved })
            await RefundAsync(payment);

        var (reservation, refunded) = await ReloadAsync(approval.ReservationId, approval.OrganizationId);
        if (refunded != null)
            await _notifier.RejectedAsync(reservation, refunded, comments);
    }

    public async Task<CancellationOutcome> CancelAsync(Reservation reservation)
    {
        var payment = await _payments.GetByReservationIdAsync(reservation.Id);
        var wasPaid = payment is { Status: PaymentStatus.Approved };
        var refunds = wasPaid && CancellationPolicy.RefundsIfCancelledAt(reservation.StartTime, _clock.UtcNow());

        await _reservations.DeleteAsync(reservation.Id, reservation.OrganizationId);

        var refunded = refunds && await RefundAsync(payment!);

        if (wasPaid)
        {
            var (cancelled, current) = await ReloadAsync(reservation.Id, reservation.OrganizationId);
            await _notifier.CancelledAsync(cancelled, current!, refunded);
        }

        return refunded ? new CancellationOutcome(true, payment!.Amount) : CancellationOutcome.WithoutRefund;
    }

    public async Task<CancellationOutcome> CancelByOrganizationAsync(Reservation reservation)
    {
        var payment = await _payments.GetByReservationIdAsync(reservation.Id);

        await _reservations.DeleteAsync(reservation.Id, reservation.OrganizationId);

        if (payment is not { Status: PaymentStatus.Approved })
            return CancellationOutcome.WithoutRefund;

        if (!await RefundAsync(payment))
            throw new InvalidOperationException("La reserva quedó cancelada, pero no se pudo devolver el pago.");

        var (cancelled, refunded) = await ReloadAsync(reservation.Id, reservation.OrganizationId);
        await _notifier.CancelledByOrganizationAsync(cancelled, refunded!);

        return new CancellationOutcome(true, payment.Amount);
    }

    public async Task ExpireUnansweredAsync(int reservationId)
    {
        var payment = await _payments.GetByReservationIdAsync(reservationId);
        if (payment is not { Status: PaymentStatus.Approved }) return;

        var reservation = await _reservations.GetByIdAsync(reservationId, payment.OrganizationId);
        if (reservation?.Status != "Expired") return;

        await RefundAsync(payment);

        var (expired, refunded) = await ReloadAsync(reservationId, payment.OrganizationId);
        await _notifier.LapsedAsync(expired, refunded!);
    }

    private async Task<FeeSplit> CalculateFeeAsync(int organizationId, decimal amount)
    {
        var configured = CommissionSettings.DefaultPercent(_config);
        var org = await _orgs.GetByIdAsync(organizationId);
        var percent = PlatformFee.Resolve(org, configured);

        return PlatformFee.Split(amount, PlatformFee.IsValidPercent(percent) ? percent : configured);
    }

    private async Task<(Reservation Reservation, Payment? Payment)> ReloadAsync(int reservationId, int organizationId)
    {
        var reservation = (await _reservations.GetByIdAsync(reservationId, organizationId))!;
        var payment = await _payments.GetByReservationIdAsync(reservationId);
        return (reservation, payment);
    }

    private async Task<bool> RefundAsync(Payment payment)
    {
        var now = _clock.UtcNow();
        var entries = LedgerPostings.ForRefund(payment, now);

        if (!await _gateway.RefundAsync(payment.ProviderPaymentId))
        {
            _logger.LogWarning("El gateway no pudo reembolsar el pago {PaymentId} de la reserva {ReservationId}.",
                payment.Id, payment.ReservationId);
            return false;
        }

        return await _payments.MarkRefundedAsync(payment.ReservationId, now, entries);
    }

    private static void EnsurePayable(Reservation reservation, Payment payment, DateTime now)
    {
        if (payment.Status is PaymentStatus.Approved or PaymentStatus.Refunded || reservation.Status is "Pending" or "Confirmed")
            throw new InvalidOperationException("La reserva ya está pagada.");

        if (reservation.Status == "Expired" ||
            (reservation.Status == "PendingPayment" && (reservation.HoldUntil is null || reservation.HoldUntil <= now)))
            throw new InvalidOperationException("El plazo de pago venció.");

        if (reservation.Status != "PendingPayment")
            throw new InvalidOperationException($"La reserva ya no está esperando pago (estado: {reservation.Status}).");
    }

    private async Task ConfirmPaidReservationAsync(Reservation reservation)
    {
        var space = await _spaces.GetByIdAsync(reservation.TargetId, reservation.OrganizationId)
            ?? throw new InvalidOperationException("Espacio no encontrado.");

        if (space.RequiresApproval)
        {
            await _reservations.UpdateStatusAsync(reservation.Id, "Pending", reservation.OrganizationId);
            await _approvals.CreateAsync(new Approval
            {
                OrganizationId = reservation.OrganizationId,
                ReservationId = reservation.Id,
                Status = "Pending"
            });
            return;
        }

        await ConfirmAsync(reservation.Id, reservation.OrganizationId);
    }

    private async Task ConfirmAsync(int reservationId, int organizationId)
    {
        await _reservations.UpdateStatusAsync(reservationId, "Confirmed", organizationId);

        if (!(await _subscriptions.GetAccessAsync(organizationId)).CheckinEnabled) return;

        if (await _checkins.GetByReservationIdAsync(reservationId, organizationId) != null) return;

        await _checkins.CreateAsync(new Checkin
        {
            OrganizationId = organizationId,
            ReservationId = reservationId,
            QrToken = Guid.NewGuid().ToString("N")
        });
    }
}

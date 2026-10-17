namespace Infrastructure.Services;

using Application.Interfaces;
using Application.Payments;
using Application.Time;
using Domain.Entities;
using Domain.Enums;

public class CoworkingBookingService : ICoworkingBookingService
{
    private readonly IReservationRepository _reservations;
    private readonly IPaymentRepository _payments;
    private readonly ISpaceRepository _spaces;
    private readonly IOrganizationRepository _orgs;
    private readonly IApprovalRepository _approvals;
    private readonly ICheckinRepository _checkins;
    private readonly IPaymentGateway _gateway;
    private readonly TimeProvider _clock;

    public CoworkingBookingService(
        IReservationRepository reservations,
        IPaymentRepository payments,
        ISpaceRepository spaces,
        IOrganizationRepository orgs,
        IApprovalRepository approvals,
        ICheckinRepository checkins,
        IPaymentGateway gateway,
        TimeProvider clock)
    {
        _reservations = reservations;
        _payments = payments;
        _spaces = spaces;
        _orgs = orgs;
        _approvals = approvals;
        _checkins = checkins;
        _gateway = gateway;
        _clock = clock;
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

        if (!await _payments.MarkApprovedAsync(reservation.Id, result.ProviderPaymentId, result.StatusDetail, card, now))
            throw new InvalidOperationException("La reserva ya está pagada.");

        await ConfirmPaidReservationAsync(reservation);

        var updated = (await _reservations.GetByIdAsync(reservation.Id, reservation.OrganizationId))!;
        var paid = (await _payments.GetByReservationIdAsync(reservation.Id))!;

        return new PaymentAttempt(true, result.StatusDetail, null, updated, paid);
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

        var org = await _orgs.GetByIdAsync(organizationId);
        if (org?.CheckinEnabled != true) return;

        if (await _checkins.GetByReservationIdAsync(reservationId, organizationId) != null) return;

        await _checkins.CreateAsync(new Checkin
        {
            OrganizationId = organizationId,
            ReservationId = reservationId,
            QrToken = Guid.NewGuid().ToString("N")
        });
    }
}

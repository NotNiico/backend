namespace Infrastructure.Services;

using Application.Interfaces;
using Domain.Entities;

public class CoworkingBookingService : ICoworkingBookingService
{
    private readonly IReservationRepository _reservations;
    private readonly IPaymentRepository _payments;
    private readonly ISpaceRepository _spaces;
    private readonly IOrganizationRepository _orgs;
    private readonly IApprovalRepository _approvals;
    private readonly ICheckinRepository _checkins;

    public CoworkingBookingService(
        IReservationRepository reservations,
        IPaymentRepository payments,
        ISpaceRepository spaces,
        IOrganizationRepository orgs,
        IApprovalRepository approvals,
        ICheckinRepository checkins)
    {
        _reservations = reservations;
        _payments = payments;
        _spaces = spaces;
        _orgs = orgs;
        _approvals = approvals;
        _checkins = checkins;
    }

    public async Task<Reservation> ConfirmPaymentAsync(int reservationId, string? mpPaymentId = null, string? mpStatusDetail = null)
    {
        var payment = await _payments.GetByReservationIdAsync(reservationId)
            ?? throw new InvalidOperationException("La reserva no tiene un pago asociado.");

        var reservation = await _reservations.GetByIdAsync(reservationId, payment.OrganizationId)
            ?? throw new InvalidOperationException("Reserva no encontrada.");

        if (reservation.Status != "PendingPayment")
            throw new InvalidOperationException($"La reserva ya no está esperando pago (estado: {reservation.Status}).");

        if (!await _payments.MarkApprovedAsync(reservationId, mpPaymentId, mpStatusDetail, null, DateTime.UtcNow))
            throw new InvalidOperationException("El pago ya fue procesado.");

        var space = await _spaces.GetByIdAsync(reservation.TargetId, reservation.OrganizationId)
            ?? throw new InvalidOperationException("Espacio no encontrado.");

        if (space.RequiresApproval)
        {
            await _reservations.UpdateStatusAsync(reservationId, "Pending", reservation.OrganizationId);
            await _approvals.CreateAsync(new Approval
            {
                OrganizationId = reservation.OrganizationId,
                ReservationId = reservationId,
                Status = "Pending"
            });
        }
        else
        {
            await _reservations.UpdateStatusAsync(reservationId, "Confirmed", reservation.OrganizationId);

            var org = await _orgs.GetByIdAsync(reservation.OrganizationId);
            if (org?.CheckinEnabled == true)
            {
                await _checkins.CreateAsync(new Checkin
                {
                    OrganizationId = reservation.OrganizationId,
                    ReservationId = reservationId,
                    QrToken = Guid.NewGuid().ToString("N")
                });
            }
        }

        return (await _reservations.GetByIdAsync(reservationId, reservation.OrganizationId))!;
    }
}

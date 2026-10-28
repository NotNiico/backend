namespace Application.Tests.Payments;

using Application.DTOs.Coworking;
using Domain.Entities;
using Domain.Enums;
using Xunit;

public class CoworkingReservationDtoTests
{
    private static readonly DateTime Now = new(2026, 10, 27, 12, 0, 0);

    private static Reservation Reservation(DateTime start) => new()
    {
        Id = 10,
        UserId = 4,
        User = new User { FullName = "Ana Gómez", Email = "ana@example.com" },
        Type = ReservationType.Space,
        TargetId = 2,
        TargetName = "Sala Norte",
        StartTime = start,
        EndTime = start.AddHours(2),
        Status = "Confirmed",
        HoldUntil = Now.AddMinutes(10),
    };

    private static Payment Payment(PaymentStatus status) => new()
    {
        Amount = 3000m,
        Currency = "ARS",
        Status = status,
        CardBrand = "Visa",
        CardLast4 = "4242",
        ProviderPaymentId = "SIM-1",
        PaidAt = Now.AddDays(-1),
    };

    [Fact]
    public void Approved_payment_with_enough_notice_refunds()
    {
        var dto = CoworkingReservationDto.From(Reservation(Now.AddDays(2)), Payment(PaymentStatus.Approved), Now);

        Assert.True(dto.RefundsIfCancelledNow);
    }

    [Fact]
    public void Approved_payment_exactly_at_the_notice_still_refunds()
    {
        var dto = CoworkingReservationDto.From(Reservation(Now.AddHours(24)), Payment(PaymentStatus.Approved), Now);

        Assert.True(dto.RefundsIfCancelledNow);
    }

    [Fact]
    public void Approved_payment_inside_the_notice_does_not_refund()
    {
        var dto = CoworkingReservationDto.From(
            Reservation(Now.AddHours(24).AddMinutes(-1)), Payment(PaymentStatus.Approved), Now);

        Assert.False(dto.RefundsIfCancelledNow);
    }

    [Theory]
    [InlineData(PaymentStatus.Pending)]
    [InlineData(PaymentStatus.Rejected)]
    [InlineData(PaymentStatus.Refunded)]
    public void Only_an_approved_payment_can_refund(PaymentStatus status)
    {
        var dto = CoworkingReservationDto.From(Reservation(Now.AddDays(2)), Payment(status), Now);

        Assert.False(dto.RefundsIfCancelledNow);
    }

    [Fact]
    public void Without_payment_it_is_not_coworking_and_does_not_refund()
    {
        var dto = CoworkingReservationDto.From(Reservation(Now.AddDays(2)), null, Now);

        Assert.False(dto.IsCoworking);
        Assert.Null(dto.Payment);
        Assert.False(dto.RefundsIfCancelledNow);
    }

    [Fact]
    public void With_payment_it_is_coworking_and_carries_the_summary()
    {
        var dto = CoworkingReservationDto.From(Reservation(Now.AddDays(2)), Payment(PaymentStatus.Approved), Now);

        Assert.True(dto.IsCoworking);
        Assert.NotNull(dto.Payment);
        Assert.Equal(3000m, dto.Payment.Amount);
        Assert.Equal("Approved", dto.Payment.Status);
        Assert.Equal("4242", dto.Payment.CardLast4);
    }

    [Fact]
    public void Copies_the_reservation_fields()
    {
        var reservation = Reservation(Now.AddDays(2));
        reservation.Approval = new Approval
        {
            Comments = "Ok",
            DecidedAt = Now,
            Approver = new User { FullName = "Admin" },
        };

        var dto = CoworkingReservationDto.From(reservation, null, Now);

        Assert.Equal(10, dto.Id);
        Assert.Equal("Ana Gómez", dto.UserFullName);
        Assert.Equal("ana@example.com", dto.UserEmail);
        Assert.Equal("Sala Norte", dto.TargetName);
        Assert.Equal(reservation.StartTime, dto.StartTime);
        Assert.Equal(reservation.HoldUntil, dto.HoldUntil);
        Assert.Equal("Ok", dto.ApprovalComments);
        Assert.Equal("Admin", dto.ApproverName);
    }

    [Fact]
    public void Tolerates_a_reservation_without_user_or_approval()
    {
        var reservation = Reservation(Now.AddDays(2));
        reservation.User = null!;

        var dto = CoworkingReservationDto.From(reservation, null, Now);

        Assert.Null(dto.UserFullName);
        Assert.Null(dto.ApproverName);
        Assert.Null(dto.ApprovalDecidedAt);
    }
}

namespace Application.Tests.Reports;

using Application.Reports;
using Application.Scheduling;
using Application.Time;
using Domain.Entities;
using Domain.Enums;
using Xunit;

public class OccupancyCalculatorTests
{
    private static readonly TimeZoneInfo BuenosAires = AppTimeZone.Resolve(AppTimeZone.DefaultId);

    private static readonly DateTime Monday = new(2026, 11, 2);
    private static readonly DateTime From = Utc(Monday);
    private static readonly DateTime To = Utc(Monday.AddDays(7));
    private static readonly DateTime Now = Utc(Monday.AddDays(30));

    private static DateTime Utc(DateTime local) => AppTimeZone.ToUtc(local, BuenosAires);

    private static List<BusinessHours> Weekdays(int open, int close) =>
        Enum.GetValues<DayOfWeek>()
            .Select(day => new BusinessHours
            {
                DayOfWeek = day,
                IsOpen = day != DayOfWeek.Saturday && day != DayOfWeek.Sunday,
                OpenTime = new TimeOnly(open, 0),
                CloseTime = new TimeOnly(close, 0),
            })
            .ToList();

    private static ReportTarget Space(int id = 1, DateTime? createdAt = null) => new()
    {
        Type = ReservationType.Space,
        Id = id,
        Name = $"Sala {id}",
        IsActive = true,
        CreatedAt = Utc(createdAt ?? Monday.AddMonths(-1)),
        Hours = Weekdays(9, 18),
    };

    private static ReportTarget DailyResource(int quantity) => new()
    {
        Type = ReservationType.Resource,
        Id = 7,
        Name = "Notebook",
        IsActive = true,
        CreatedAt = Utc(Monday.AddMonths(-1)),
        Quantity = quantity,
        BookingMode = BookingMode.Daily,
        Hours = Weekdays(9, 18),
    };

    private static ReportReservation Booking(
        DateTime localStart,
        DateTime localEnd,
        string status = "Confirmed",
        int targetId = 1,
        ReservationType type = ReservationType.Space,
        int quantity = 1,
        int userId = 10,
        bool external = false,
        bool hasCheckin = false,
        bool attended = false) => new()
    {
        Type = type,
        TargetId = targetId,
        Quantity = quantity,
        UserId = userId,
        IsExternal = external,
        StartTime = Utc(localStart),
        EndTime = Utc(localEnd),
        Status = status,
        HasCheckin = hasCheckin,
        CheckedInAt = attended ? Utc(localStart) : null,
    };

    private static Application.DTOs.Reports.OccupancyReportDto Build(
        IReadOnlyList<ReportReservation> reservations,
        IReadOnlyList<ReportTarget> targets,
        int activeUsers = 10) =>
        OccupancyCalculator.Build(new ReportData(reservations, targets, activeUsers), BuenosAires, From, To, Now);

    [Fact]
    public void A_space_booked_every_open_hour_of_the_week_is_fully_occupied()
    {
        var bookings = Enumerable.Range(0, 5)
            .Select(d => Booking(Monday.AddDays(d).AddHours(9), Monday.AddDays(d).AddHours(18)))
            .ToList();

        var report = Build(bookings, [Space()]);

        Assert.Equal(45, report.Spaces[0].Available);
        Assert.Equal(45, report.Spaces[0].Reserved);
        Assert.Equal(1, report.Spaces[0].Occupancy);
        Assert.Equal(1, report.Summary.SpaceOccupancy);
    }

    [Fact]
    public void Nine_hours_out_of_forty_five_is_twenty_percent()
    {
        var report = Build([Booking(Monday.AddHours(9), Monday.AddHours(18))], [Space()]);

        Assert.Equal(0.2, report.Spaces[0].Occupancy);
    }

    [Fact]
    public void Hours_booked_after_closing_time_do_not_count()
    {
        var report = Build([Booking(Monday.AddHours(17), Monday.AddHours(20))], [Space()]);

        Assert.Equal(1, report.Spaces[0].Reserved);
    }

    [Fact]
    public void A_booking_that_starts_before_the_period_is_clipped_to_it()
    {
        var friday = Monday.AddDays(-3);
        var report = Build([Booking(friday.AddHours(9), Monday.AddHours(11))], [Space()]);

        Assert.Equal(2, report.Spaces[0].Reserved);
    }

    [Fact]
    public void Only_confirmed_bookings_occupy_the_space()
    {
        var report = Build(
            [
                Booking(Monday.AddHours(9), Monday.AddHours(10), "Cancelled"),
                Booking(Monday.AddHours(10), Monday.AddHours(11), "Rejected"),
                Booking(Monday.AddHours(11), Monday.AddHours(12), "Pending"),
            ],
            [Space()]);

        Assert.Equal(0, report.Spaces[0].Reserved);
        Assert.Equal(1, report.Spaces[0].Cancellations);
        Assert.Equal(1, report.Summary.Cancelled);
        Assert.Equal(0.3333, report.Summary.CancellationRate);
    }

    [Fact]
    public void A_space_created_mid_period_is_available_only_since_then()
    {
        var report = Build([], [Space(createdAt: Monday.AddDays(3))]);

        Assert.Equal(18, report.Spaces[0].Available);
    }

    [Fact]
    public void A_daily_resource_counts_units_per_open_day()
    {
        var booking = Booking(
            Monday.AddHours(9), Monday.AddDays(2).AddHours(18),
            targetId: 7, type: ReservationType.Resource);

        var report = Build([booking], [DailyResource(quantity: 2)]);

        Assert.Equal("days", report.Resources[0].Unit);
        Assert.Equal(10, report.Resources[0].Available);
        Assert.Equal(3, report.Resources[0].Reserved);
        Assert.Equal(0.3, report.Resources[0].Occupancy);
    }

    [Fact]
    public void Without_check_in_rows_there_is_no_attendance()
    {
        var report = Build([Booking(Monday.AddHours(9), Monday.AddHours(10))], [Space()]);

        Assert.Null(report.Summary.Attendance);
    }

    [Fact]
    public void Attendance_counts_only_finished_bookings_that_asked_for_check_in()
    {
        var report = Build(
            [
                Booking(Monday.AddHours(9), Monday.AddHours(10), hasCheckin: true, attended: true),
                Booking(Monday.AddHours(10), Monday.AddHours(12), hasCheckin: true),
                Booking(Monday.AddHours(13), Monday.AddHours(14)),
            ],
            [Space()]);

        var attendance = report.Summary.Attendance!;
        Assert.Equal(2, attendance.Expected);
        Assert.Equal(1, attendance.Attended);
        Assert.Equal(1, attendance.NoShows);
        Assert.Equal(0.5, attendance.Rate);
        Assert.Equal(2, attendance.LostHours);
        Assert.Equal(1, report.Spaces[0].NoShows);
    }

    [Fact]
    public void Coworking_bookings_are_never_expected_to_check_in()
    {
        var report = Build(
            [Booking(Monday.AddHours(9), Monday.AddHours(10), external: true, hasCheckin: true)],
            [Space()]);

        Assert.Null(report.Summary.Attendance);
        Assert.Equal(0, report.Spaces[0].NoShows);
    }

    [Fact]
    public void A_booking_that_has_not_finished_is_not_a_no_show()
    {
        var report = OccupancyCalculator.Build(
            new ReportData([Booking(Monday.AddHours(9), Monday.AddHours(10), hasCheckin: true)], [Space()], 10),
            BuenosAires, From, To, Utc(Monday.AddHours(9).AddMinutes(30)));

        Assert.Null(report.Summary.Attendance);
        Assert.Equal(1, report.Summary.Scheduled);
        Assert.Equal(0, report.Summary.Completed);
    }

    [Fact]
    public void Peak_hours_are_split_by_local_weekday_and_hour()
    {
        var report = Build([Booking(Monday.AddHours(10).AddMinutes(30), Monday.AddHours(12))], [Space()]);

        Assert.Equal(2, report.PeakHours.Count);
        Assert.Contains(report.PeakHours, c => c.DayOfWeek == 1 && c.Hour == 10 && c.Hours == 0.5);
        Assert.Contains(report.PeakHours, c => c.DayOfWeek == 1 && c.Hour == 11 && c.Hours == 1);
    }

    [Fact]
    public void A_week_is_reported_day_by_day_with_empty_days_included()
    {
        var report = Build([Booking(Monday.AddDays(1).AddHours(9), Monday.AddDays(1).AddHours(10))], [Space()]);

        Assert.Equal("day", report.TrendGranularity);
        Assert.Equal(7, report.Trend.Count);
        Assert.Equal(1, report.Trend[1].Confirmed);
        Assert.Equal(0, report.Trend[0].Confirmed);
    }

    [Theory]
    [InlineData(45, "day")]
    [InlineData(46, "week")]
    [InlineData(180, "week")]
    [InlineData(181, "month")]
    public void The_trend_gets_coarser_as_the_period_grows(int days, string expected)
    {
        Assert.Equal(expected, OccupancyCalculator.TrendGranularity(Monday, Monday.AddDays(days)));
    }

    [Fact]
    public void Approvals_report_the_rate_and_the_median_response_time()
    {
        ReportReservation Decided(string status, int minutes) => new()
        {
            Type = ReservationType.Space,
            TargetId = 1,
            StartTime = Utc(Monday.AddHours(9)),
            EndTime = Utc(Monday.AddHours(10)),
            Status = status == "Approved" ? "Confirmed" : "Rejected",
            ApprovalStatus = status,
            ApprovalCreatedAt = From,
            ApprovalDecidedAt = From.AddMinutes(minutes),
        };

        var report = Build([Decided("Approved", 10), Decided("Approved", 30), Decided("Rejected", 500)], [Space()]);

        Assert.Equal(2, report.Approvals.Approved);
        Assert.Equal(1, report.Approvals.Rejected);
        Assert.Equal(0.6667, report.Approvals.ApprovalRate);
        Assert.Equal(30, report.Approvals.MedianResponseMinutes);
    }

    [Fact]
    public void Coworking_customers_are_reported_apart_and_do_not_count_as_team_adoption()
    {
        var report = Build(
            [
                Booking(Monday.AddHours(9), Monday.AddHours(12), userId: 1),
                Booking(Monday.AddHours(12), Monday.AddHours(13), userId: 99, external: true),
            ],
            [Space()]);

        Assert.Equal(1, report.Summary.UsersWhoBooked);
        Assert.Equal(1, report.Coworking!.Hours);
        Assert.Equal(0.25, report.Coworking.Share);
    }

    [Fact]
    public void An_inactive_space_appears_only_if_it_had_bookings()
    {
        var idle = Space(2);
        idle.IsActive = false;
        var used = Space(3);
        used.IsActive = false;

        var report = Build([Booking(Monday.AddHours(9), Monday.AddHours(10), targetId: 3)], [Space(), idle, used]);

        Assert.Equal([3, 1], report.Spaces.Select(s => s.Id));
    }
}

namespace Application.Reports;

using Application.DTOs.Reports;
using Application.Time;
using Domain.Enums;

public static class OccupancyCalculator
{
    public const int DailyTrendMaxDays = 45;
    public const int WeeklyTrendMaxDays = 180;

    private const string Confirmed = "Confirmed";
    private const string Pending = "Pending";
    private const string Cancelled = "Cancelled";
    private const string Rejected = "Rejected";
    private const string Expired = "Expired";

    private sealed record LocalReservation(ReportReservation Row, DateTime Start, DateTime End);

    public static OccupancyReportDto Build(
        ReportData data,
        TimeZoneInfo zone,
        DateTime fromUtc,
        DateTime toUtc,
        DateTime nowUtc)
    {
        var from = AppTimeZone.ToLocal(fromUtc, zone);
        var to = AppTimeZone.ToLocal(toUtc, zone);

        var reservations = data.Reservations
            .Select(r => new LocalReservation(r, AppTimeZone.ToLocal(r.StartTime, zone), AppTimeZone.ToLocal(r.EndTime, zone)))
            .ToList();

        var byTarget = reservations.ToLookup(r => (r.Row.Type, r.Row.TargetId));

        var targets = data.Targets
            .Where(t => t.IsActive || byTarget.Contains((t.Type, t.Id)))
            .Select(t => BuildTarget(t, byTarget[(t.Type, t.Id)], zone, from, to, nowUtc))
            .ToList();

        var spaces = targets.Where(t => t.Target.Type == ReservationType.Space).ToList();
        var resources = targets.Where(t => t.Target.Type == ReservationType.Resource).ToList();

        var spaceRows = reservations.Where(r => r.Row.Type == ReservationType.Space && r.Row.Status == Confirmed).ToList();
        var granularity = TrendGranularity(from, to);

        return new OccupancyReportDto
        {
            From = fromUtc,
            To = toUtc,
            TimeZoneId = zone.Id,
            Summary = BuildSummary(data, reservations, spaces, nowUtc),
            Spaces = Sorted(spaces),
            Resources = Sorted(resources),
            PeakHours = BuildPeakHours(spaceRows, from, to),
            TrendGranularity = granularity,
            Trend = BuildTrend(reservations, from, to, granularity),
            Approvals = BuildApprovals(data.Reservations),
            Coworking = BuildCoworking(spaces, spaceRows, data.Targets, from, to),
        };
    }

    public static string TrendGranularity(DateTime from, DateTime to)
    {
        var days = (to - from).TotalDays;
        if (days <= DailyTrendMaxDays) return "day";
        return days <= WeeklyTrendMaxDays ? "week" : "month";
    }

    public static IEnumerable<(DateTime Open, DateTime Close)> OpenIntervals(ReportTarget target, DateTime from, DateTime to)
    {
        for (var day = from.Date; day < to; day = day.AddDays(1))
        {
            var hours = target.Hours.FirstOrDefault(h => h.DayOfWeek == day.DayOfWeek);
            if (hours is null || !hours.IsOpen) continue;

            var open = Later(day + hours.OpenTime.ToTimeSpan(), from);
            var close = Earlier(day + hours.CloseTime.ToTimeSpan(), to);
            if (open < close) yield return (open, close);
        }
    }

    public static double Capacity(ReportTarget target, DateTime from, DateTime to)
    {
        var intervals = OpenIntervals(target, from, to).ToList();
        return target.BookingMode == BookingMode.Daily
            ? intervals.Count
            : intervals.Sum(i => (i.Close - i.Open).TotalHours);
    }

    private sealed record TargetResult(ReportTarget Target, TargetOccupancyDto Dto);

    private static TargetResult BuildTarget(
        ReportTarget target,
        IEnumerable<LocalReservation> reservations,
        TimeZoneInfo zone,
        DateTime from,
        DateTime to,
        DateTime nowUtc)
    {
        var since = Later(from, AppTimeZone.ToLocal(target.CreatedAt, zone));
        var available = Capacity(target, since, to) * target.Quantity;

        var rows = reservations.ToList();
        var confirmed = rows.Where(r => r.Row.Status == Confirmed).ToList();
        var reserved = confirmed.Sum(r => Used(target, r, from, to));

        return new TargetResult(target, new TargetOccupancyDto
        {
            Id = target.Id,
            Name = target.Name,
            IsActive = target.IsActive,
            Unit = target.BookingMode == BookingMode.Daily ? "days" : "hours",
            Available = Round(available),
            Reserved = Round(reserved),
            Occupancy = available > 0 ? Rate(Math.Min(reserved, available), available) : null,
            Reservations = confirmed.Count,
            NoShows = confirmed.Count(r => IsNoShow(r.Row, nowUtc)),
            Cancellations = rows.Count(r => r.Row.Status == Cancelled),
        });
    }

    private static double Used(ReportTarget target, LocalReservation r, DateTime from, DateTime to) =>
        Capacity(target, Later(r.Start, from), Earlier(r.End, to)) * Math.Max(1, r.Row.Quantity);

    private static List<TargetOccupancyDto> Sorted(IEnumerable<TargetResult> targets) =>
        targets.Select(t => t.Dto)
            .OrderByDescending(t => t.Occupancy ?? -1)
            .ThenBy(t => t.Name)
            .ToList();

    private static OccupancySummaryDto BuildSummary(
        ReportData data,
        List<LocalReservation> reservations,
        List<TargetResult> spaces,
        DateTime nowUtc)
    {
        var rows = reservations.Select(r => r.Row).ToList();
        var confirmed = rows.Where(r => r.Status == Confirmed).ToList();
        var cancelled = rows.Count(r => r.Status == Cancelled);

        var available = spaces.Sum(s => s.Dto.Available);
        var reserved = spaces.Sum(s => Math.Min(s.Dto.Reserved, s.Dto.Available));

        return new OccupancySummaryDto
        {
            SpaceOccupancy = available > 0 ? Rate(reserved, available) : null,
            ReservedHours = Round(reserved),
            AvailableHours = Round(available),
            TotalReservations = rows.Count,
            Completed = confirmed.Count(r => r.EndTime <= nowUtc),
            Scheduled = confirmed.Count(r => r.EndTime > nowUtc),
            Cancelled = cancelled,
            CancellationRate = rows.Count > 0 ? Rate(cancelled, rows.Count) : 0,
            Attendance = BuildAttendance(confirmed, nowUtc),
            ActiveUsers = data.ActiveUsers,
            UsersWhoBooked = rows
                .Where(r => !r.IsExternal && r.Status is Confirmed or Pending)
                .Select(r => r.UserId)
                .Distinct()
                .Count(),
        };
    }

    private static AttendanceDto? BuildAttendance(List<ReportReservation> confirmed, DateTime nowUtc)
    {
        var expected = confirmed.Where(r => r.HasCheckin && !r.IsExternal && r.EndTime <= nowUtc).ToList();
        if (expected.Count == 0) return null;

        var noShows = expected.Where(r => r.CheckedInAt is null).ToList();

        return new AttendanceDto
        {
            Expected = expected.Count,
            Attended = expected.Count - noShows.Count,
            NoShows = noShows.Count,
            Rate = Rate(expected.Count - noShows.Count, expected.Count),
            LostHours = Round(noShows
                .Where(r => r.Type == ReservationType.Space)
                .Sum(r => (r.EndTime - r.StartTime).TotalHours)),
        };
    }

    private static bool IsNoShow(ReportReservation r, DateTime nowUtc) =>
        r.Status == Confirmed && r.HasCheckin && !r.IsExternal && r.CheckedInAt is null && r.EndTime <= nowUtc;

    private static List<PeakHourDto> BuildPeakHours(List<LocalReservation> spaceRows, DateTime from, DateTime to)
    {
        var minutes = new double[7, 24];

        foreach (var r in spaceRows)
        {
            var cursor = Later(r.Start, from);
            var end = Earlier(r.End, to);

            while (cursor < end)
            {
                var next = Earlier(cursor.Date.AddHours(cursor.Hour + 1), end);
                minutes[(int)cursor.DayOfWeek, cursor.Hour] += (next - cursor).TotalMinutes;
                cursor = next;
            }
        }

        var cells = new List<PeakHourDto>();
        for (var day = 0; day < 7; day++)
            for (var hour = 0; hour < 24; hour++)
                if (minutes[day, hour] > 0)
                    cells.Add(new PeakHourDto { DayOfWeek = day, Hour = hour, Hours = Round(minutes[day, hour] / 60) });

        return cells;
    }

    private static List<TrendBucketDto> BuildTrend(
        List<LocalReservation> reservations,
        DateTime from,
        DateTime to,
        string granularity)
    {
        var buckets = new SortedDictionary<DateOnly, TrendBucketDto>();

        for (var start = BucketStart(from, granularity); start < DateOnly.FromDateTime(to.AddTicks(-1)).AddDays(1); start = NextBucket(start, granularity))
            buckets[start] = new TrendBucketDto { Start = start };

        foreach (var r in reservations)
        {
            var key = BucketStart(Later(r.Start, from), granularity);
            if (!buckets.TryGetValue(key, out var bucket)) continue;

            switch (r.Row.Status)
            {
                case Confirmed: bucket.Confirmed++; break;
                case Pending: bucket.Pending++; break;
                case Cancelled: bucket.Cancelled++; break;
                case Rejected: bucket.Rejected++; break;
                case Expired: bucket.Expired++; break;
            }
        }

        return buckets.Values.ToList();
    }

    private static DateOnly BucketStart(DateTime local, string granularity)
    {
        var day = DateOnly.FromDateTime(local);
        return granularity switch
        {
            "week" => day.AddDays(-(((int)day.DayOfWeek + 6) % 7)),
            "month" => new DateOnly(day.Year, day.Month, 1),
            _ => day,
        };
    }

    private static DateOnly NextBucket(DateOnly start, string granularity) => granularity switch
    {
        "week" => start.AddDays(7),
        "month" => start.AddMonths(1),
        _ => start.AddDays(1),
    };

    private static ApprovalOutcomesDto BuildApprovals(IReadOnlyList<ReportReservation> rows)
    {
        var approved = rows.Count(r => r.ApprovalStatus == "Approved");
        var rejected = rows.Count(r => r.ApprovalStatus == Rejected);
        var expired = rows.Count(r => r.ApprovalStatus == Expired);
        var decided = approved + rejected + expired;

        var responses = rows
            .Where(r => r.ApprovalStatus is "Approved" or Rejected
                && r.ApprovalCreatedAt is not null && r.ApprovalDecidedAt is not null)
            .Select(r => (r.ApprovalDecidedAt!.Value - r.ApprovalCreatedAt!.Value).TotalMinutes)
            .OrderBy(m => m)
            .ToList();

        return new ApprovalOutcomesDto
        {
            Approved = approved,
            Rejected = rejected,
            Expired = expired,
            Pending = rows.Count(r => r.ApprovalStatus == Pending),
            ApprovalRate = decided > 0 ? Rate(approved, decided) : null,
            MedianResponseMinutes = responses.Count > 0 ? Math.Round(Median(responses), 0) : null,
        };
    }

    private static double Median(List<double> sorted)
    {
        var middle = sorted.Count / 2;
        return sorted.Count % 2 == 1 ? sorted[middle] : (sorted[middle - 1] + sorted[middle]) / 2;
    }

    private static CoworkingShareDto? BuildCoworking(
        List<TargetResult> spaces,
        List<LocalReservation> spaceRows,
        IReadOnlyList<ReportTarget> targets,
        DateTime from,
        DateTime to)
    {
        var external = spaceRows.Where(r => r.Row.IsExternal).ToList();
        if (external.Count == 0) return null;

        var byId = targets.Where(t => t.Type == ReservationType.Space).ToDictionary(t => t.Id);
        var hours = external.Sum(r => byId.TryGetValue(r.Row.TargetId, out var target) ? Used(target, r, from, to) : 0);
        var total = spaces.Sum(s => s.Dto.Reserved);

        return new CoworkingShareDto
        {
            Hours = Round(hours),
            Share = total > 0 ? Rate(Math.Min(hours, total), total) : 0,
            Reservations = external.Count,
        };
    }

    private static DateTime Later(DateTime a, DateTime b) => a > b ? a : b;

    private static DateTime Earlier(DateTime a, DateTime b) => a < b ? a : b;

    private static double Round(double value) => Math.Round(value, 1);

    private static double Rate(double part, double total) => Math.Round(part / total, 4);
}

namespace Infrastructure.Repositories;

using Application.Sorting;
using Domain.Enums;

internal static class ReservationSortSql
{
    public static string OrderBy(ReservationSort sort)
    {
        var dir = sort.Direction == SortDirection.Desc ? "DESC" : "ASC";

        return sort.Field switch
        {
            ReservationSortField.Time =>
                $"ORDER BY CAST(DATEADD(minute, {sort.UtcOffsetMinutes}, r.StartTime) AS time) {dir}, r.StartTime {dir}, r.Id",
            ReservationSortField.User =>
                $"ORDER BY u.FullName {dir}, r.StartTime DESC, r.Id",
            _ => $"ORDER BY r.StartTime {dir}, r.Id"
        };
    }
}

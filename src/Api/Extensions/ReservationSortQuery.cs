namespace Api.Extensions;

using Application.Interfaces;
using Application.Sorting;
using Application.Time;
using Domain.Enums;

public static class ReservationSortQuery
{
    public static async Task<ReservationSort?> BuildAsync(
        ReservationSortField? field,
        SortDirection? direction,
        int organizationId,
        IOrganizationRepository orgRepo,
        TimeProvider clock)
    {
        if (field is null) return null;

        var offsetMinutes = 0;
        if (field == ReservationSortField.Time)
        {
            var org = await orgRepo.GetByIdAsync(organizationId);
            var zone = AppTimeZone.Resolve(org?.TimeZoneId);
            offsetMinutes = (int)zone.GetUtcOffset(clock.UtcNow()).TotalMinutes;
        }

        return new ReservationSort(field.Value, direction ?? SortDirection.Asc, offsetMinutes);
    }
}

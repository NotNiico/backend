namespace Application.Sorting;

using Domain.Enums;

public record ReservationSort(ReservationSortField Field, SortDirection Direction, int UtcOffsetMinutes);

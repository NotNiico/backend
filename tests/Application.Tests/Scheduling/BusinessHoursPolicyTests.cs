namespace Application.Tests.Scheduling;

using Application.DTOs;
using Application.Scheduling;
using Domain.Entities;
using Xunit;

public class BusinessHoursPolicyTests
{
    private static readonly DateTime Monday = new(2026, 9, 28);
    private static readonly DateTime Friday = new(2026, 10, 2);
    private static readonly DateTime Saturday = new(2026, 9, 26);

    private static List<BusinessHours> WeekdaysNineToSix() =>
        Enum.GetValues<DayOfWeek>()
            .Select(d => new BusinessHours
            {
                DayOfWeek = d,
                IsOpen = d is not (DayOfWeek.Saturday or DayOfWeek.Sunday),
                OpenTime = new TimeOnly(9, 0),
                CloseTime = new TimeOnly(18, 0),
            })
            .ToList();

    private static List<BusinessHoursDto> WeekDto() =>
        Enumerable.Range(0, 7)
            .Select(d => new BusinessHoursDto
            {
                DayOfWeek = d,
                IsOpen = d is not (0 or 6),
                OpenTime = "09:00",
                CloseTime = "18:00",
            })
            .ToList();

    private static string? Validate(DateTime start, DateTime end, int min = 60, int max = 480) =>
        BusinessHoursPolicy.Validate(WeekdaysNineToSix(), min, max, start, end);

    [Fact]
    public void Validate_accepts_a_slot_inside_business_hours()
    {
        Assert.Null(Validate(Monday.AddHours(9), Monday.AddHours(11)));
    }

    [Fact]
    public void Validate_accepts_a_slot_that_ends_exactly_at_closing()
    {
        Assert.Null(Validate(Monday.AddHours(16), Monday.AddHours(18)));
    }

    [Fact]
    public void Validate_rejects_a_reservation_spanning_two_days()
    {
        Assert.Equal(
            "La reserva tiene que empezar y terminar el mismo día.",
            Validate(Monday.AddHours(17), Monday.AddDays(1).AddHours(10)));
    }

    [Fact]
    public void Validate_rejects_a_closed_day()
    {
        Assert.Equal(
            "No se puede reservar este espacio los sábados.",
            Validate(Saturday.AddHours(10), Saturday.AddHours(11)));
    }

    [Fact]
    public void Validate_treats_a_missing_day_as_closed()
    {
        var schedule = WeekdaysNineToSix().Where(h => h.DayOfWeek != DayOfWeek.Monday);

        Assert.Equal(
            "No se puede reservar este espacio los lunes.",
            BusinessHoursPolicy.Validate(schedule, 60, 480, Monday.AddHours(9), Monday.AddHours(10)));
    }

    [Fact]
    public void Validate_uses_the_given_subject_in_messages()
    {
        Assert.Equal(
            "No se puede reservar este recurso los sábados.",
            BusinessHoursPolicy.Validate(
                WeekdaysNineToSix(), 60, 480, Saturday.AddHours(10), Saturday.AddHours(11),
                BusinessHoursPolicy.ResourceSubject));
    }

    [Theory]
    [InlineData(8, 10)]
    [InlineData(17, 19)]
    public void Validate_rejects_slots_outside_business_hours(int startHour, int endHour)
    {
        Assert.Equal(
            "Los lunes este espacio se puede reservar de 09:00 a 18:00.",
            Validate(Monday.AddHours(startHour), Monday.AddHours(endHour)));
    }

    [Fact]
    public void Validate_rejects_a_slot_shorter_than_the_minimum()
    {
        Assert.Equal(
            "La reserva mínima de este espacio es de 1 hora.",
            Validate(Monday.AddHours(9), Monday.AddHours(9).AddMinutes(30)));
    }

    [Fact]
    public void Validate_rejects_a_slot_longer_than_the_maximum()
    {
        Assert.Equal(
            "La reserva máxima de este espacio es de 3 horas.",
            Validate(Monday.AddHours(9), Monday.AddHours(13), max: 180));
    }

    [Fact]
    public void Validate_rejects_a_duration_that_is_not_a_multiple_of_the_minimum()
    {
        Assert.Equal(
            "La duración tiene que ser múltiplo de 1 hora.",
            Validate(Monday.AddHours(9), Monday.AddHours(10).AddMinutes(30)));
    }

    [Fact]
    public void Validate_rejects_a_start_not_aligned_with_opening()
    {
        Assert.Equal(
            "Los horarios de este espacio arrancan cada 1 hora desde las 09:00.",
            Validate(Monday.AddHours(9).AddMinutes(30), Monday.AddHours(10).AddMinutes(30)));
    }

    private static string? ValidateDaily(DateTime start, DateTime end, int min = 1, int max = 5) =>
        BusinessHoursPolicy.ValidateDaily(WeekdaysNineToSix(), min, max, start, end);

    [Fact]
    public void ValidateDaily_accepts_pickup_at_opening_and_return_at_closing()
    {
        Assert.Null(ValidateDaily(Monday.AddHours(9), Monday.AddDays(2).AddHours(18)));
    }

    [Fact]
    public void ValidateDaily_accepts_a_single_day_loan()
    {
        Assert.Null(ValidateDaily(Monday.AddHours(9), Monday.AddHours(18)));
    }

    [Fact]
    public void ValidateDaily_rejects_pickup_on_a_closed_day()
    {
        Assert.Equal(
            "No se puede retirar este recurso los sábados.",
            ValidateDaily(Saturday.AddHours(9), Saturday.AddDays(2).AddHours(18)));
    }

    [Fact]
    public void ValidateDaily_rejects_return_on_a_closed_day()
    {
        Assert.Equal(
            "No se puede devolver este recurso los domingos.",
            ValidateDaily(Friday.AddHours(9), Friday.AddDays(2).AddHours(18)));
    }

    [Fact]
    public void ValidateDaily_rejects_pickup_other_than_opening_time()
    {
        Assert.Equal(
            "El retiro es a las 09:00.",
            ValidateDaily(Monday.AddHours(10), Monday.AddHours(18)));
    }

    [Fact]
    public void ValidateDaily_rejects_return_other_than_closing_time()
    {
        Assert.Equal(
            "La devolución es a las 18:00.",
            ValidateDaily(Monday.AddHours(9), Monday.AddHours(17)));
    }

    [Fact]
    public void ValidateDaily_rejects_a_loan_shorter_than_the_minimum()
    {
        Assert.Equal(
            "El préstamo mínimo de este recurso es de 2 días.",
            ValidateDaily(Monday.AddHours(9), Monday.AddHours(18), min: 2));
    }

    [Fact]
    public void ValidateDaily_rejects_a_loan_longer_than_the_maximum()
    {
        Assert.Equal(
            "El préstamo máximo de este recurso es de 5 días.",
            ValidateDaily(Monday.AddHours(9), Monday.AddDays(7).AddHours(18)));
    }

    [Fact]
    public void TryParse_accepts_a_full_week()
    {
        var ok = BusinessHoursPolicy.TryParse(WeekDto(), 7, out var hours, out var error);

        Assert.True(ok);
        Assert.Null(error);
        Assert.Equal(7, hours.Count);
        Assert.All(hours, h => Assert.Equal(7, h.OwnerId));
        Assert.All(hours, h => Assert.Equal(new TimeOnly(9, 0), h.OpenTime));
        Assert.False(hours.Single(h => h.DayOfWeek == DayOfWeek.Sunday).IsOpen);
    }

    [Fact]
    public void TryParse_rejects_an_invalid_day_of_week()
    {
        var dto = WeekDto();
        dto[0].DayOfWeek = 7;

        Assert.False(BusinessHoursPolicy.TryParse(dto, 1, out _, out var error));
        Assert.Equal("Día de la semana inválido: 7.", error);
    }

    [Theory]
    [InlineData("9:00", "18:00")]
    [InlineData("09:00", "6pm")]
    [InlineData(null, "18:00")]
    public void TryParse_rejects_times_not_in_HHmm(string? open, string close)
    {
        var dto = WeekDto();
        dto[1].OpenTime = open!;
        dto[1].CloseTime = close;

        Assert.False(BusinessHoursPolicy.TryParse(dto, 1, out _, out var error));
        Assert.Equal("Los horarios tienen que venir en formato HH:mm.", error);
    }

    [Theory]
    [InlineData("18:00", "09:00")]
    [InlineData("09:00", "09:00")]
    public void TryParse_rejects_a_day_that_closes_before_opening(string open, string close)
    {
        var dto = WeekDto();
        dto[1].OpenTime = open;
        dto[1].CloseTime = close;

        Assert.False(BusinessHoursPolicy.TryParse(dto, 1, out _, out var error));
        Assert.Equal("El horario de los lunes termina antes de empezar.", error);
    }

    [Fact]
    public void TryParse_rejects_a_missing_day()
    {
        var dto = WeekDto().Take(6);

        Assert.False(BusinessHoursPolicy.TryParse(dto, 1, out _, out var error));
        Assert.Equal("Hay que enviar los 7 días de la semana, sin repetir.", error);
    }

    [Fact]
    public void TryParse_rejects_a_repeated_day()
    {
        var dto = WeekDto();
        dto[0].DayOfWeek = 1;

        Assert.False(BusinessHoursPolicy.TryParse(dto, 1, out _, out var error));
        Assert.Equal("Hay que enviar los 7 días de la semana, sin repetir.", error);
    }

    [Theory]
    [InlineData(4, 60, "La duración mínima no puede ser menor a 5 minutos.")]
    [InlineData(60, 1441, "La duración máxima no puede superar las 24 horas.")]
    [InlineData(120, 60, "La duración máxima tiene que ser mayor o igual a la mínima.")]
    [InlineData(5, 1440, null)]
    [InlineData(60, 60, null)]
    public void ValidateDurationLimits_enforces_absolute_bounds(int min, int max, string? expected)
    {
        Assert.Equal(expected, BusinessHoursPolicy.ValidateDurationLimits(min, max));
    }

    [Theory]
    [InlineData(0, 5, "El préstamo mínimo tiene que ser de al menos 1 día.")]
    [InlineData(1, 366, "El préstamo máximo no puede superar los 365 días.")]
    [InlineData(5, 2, "El préstamo máximo tiene que ser mayor o igual al mínimo.")]
    [InlineData(1, 365, null)]
    [InlineData(3, 3, null)]
    public void ValidateDayLimits_enforces_absolute_bounds(int min, int max, string? expected)
    {
        Assert.Equal(expected, BusinessHoursPolicy.ValidateDayLimits(min, max));
    }

    [Theory]
    [InlineData(60, "1 hora")]
    [InlineData(120, "2 horas")]
    [InlineData(90, "1 h 30 min")]
    [InlineData(45, "45 minutos")]
    public void FormatDuration_reads_naturally(int minutes, string expected)
    {
        Assert.Equal(expected, BusinessHoursPolicy.FormatDuration(minutes));
    }

    [Theory]
    [InlineData(1, "1 día")]
    [InlineData(3, "3 días")]
    public void FormatDays_pluralizes(int days, string expected)
    {
        Assert.Equal(expected, BusinessHoursPolicy.FormatDays(days));
    }

    [Fact]
    public void Default_opens_weekdays_eight_to_seven()
    {
        var hours = BusinessHoursPolicy.Default(3);

        Assert.Equal(7, hours.Count);
        Assert.All(hours, h => Assert.Equal(3, h.OwnerId));
        Assert.All(hours, h => Assert.Equal(new TimeOnly(8, 0), h.OpenTime));
        Assert.All(hours, h => Assert.Equal(new TimeOnly(19, 0), h.CloseTime));
        Assert.Equal(
            [DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday],
            hours.Where(h => h.IsOpen).Select(h => h.DayOfWeek));
    }

    [Fact]
    public void ToDto_formats_times_as_HHmm()
    {
        var dto = BusinessHoursPolicy.ToDto(new BusinessHours
        {
            DayOfWeek = DayOfWeek.Wednesday,
            IsOpen = true,
            OpenTime = new TimeOnly(8, 5),
            CloseTime = new TimeOnly(19, 30),
        });

        Assert.Equal(3, dto.DayOfWeek);
        Assert.True(dto.IsOpen);
        Assert.Equal("08:05", dto.OpenTime);
        Assert.Equal("19:30", dto.CloseTime);
    }
}

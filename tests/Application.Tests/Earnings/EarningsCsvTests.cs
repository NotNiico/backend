namespace Application.Tests.Earnings;

using Application.Earnings;
using Application.Time;
using Domain.Enums;
using Xunit;

public class EarningsCsvTests
{
    private static readonly TimeZoneInfo Zone = AppTimeZone.Resolve(AppTimeZone.DefaultId);

    private static EarningsMovement Movement(string? customer = "Ana Pérez", string? space = "Sala Norte") => new()
    {
        OccurredAt = new DateTime(2026, 10, 20, 18, 30, 0, DateTimeKind.Utc),
        Kind = LedgerEntryKind.Sale,
        ReservationId = 115,
        SpaceName = space,
        StartTime = new DateTime(2026, 10, 25, 13, 0, 0, DateTimeKind.Utc),
        EndTime = new DateTime(2026, 10, 25, 15, 0, 0, DateTimeKind.Utc),
        CustomerName = customer,
        CustomerEmail = "ana@example.com",
        OperationId = "SIM-20261020-7K3Q9M",
        Gross = 10000,
        Commission = 1500,
        Net = 8500,
    };

    private static string[] Lines(string csv) => csv.Split(Environment.NewLine, StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    public void Writes_a_header_and_one_row_per_movement()
    {
        var lines = Lines(EarningsCsv.Build([Movement(), Movement()], Zone));

        Assert.Equal(3, lines.Length);
        Assert.StartsWith("Fecha;Tipo;Reserva;Espacio", lines[0]);
    }

    [Fact]
    public void Shows_dates_and_times_in_the_organization_zone()
    {
        var row = Lines(EarningsCsv.Build([Movement()], Zone))[1];

        Assert.StartsWith("20/10/2026 15:30;Cobro;115;Sala Norte;25/10/2026;10:00 a 12:00;", row);
    }

    [Fact]
    public void Writes_amounts_without_thousands_separators()
    {
        var row = Lines(EarningsCsv.Build([Movement()], Zone))[1];

        Assert.Contains(";10000;1500;8500;SIM-20261020-7K3Q9M", row);
    }

    [Fact]
    public void Quotes_text_that_contains_the_separator_or_quotes()
    {
        var row = Lines(EarningsCsv.Build([Movement(space: "Sala \"A\"; piso 2")], Zone))[1];

        Assert.Contains(";\"Sala \"\"A\"\"; piso 2\";", row);
    }

    [Theory]
    [InlineData("=HYPERLINK(\"x\")")]
    [InlineData("+54 11")]
    [InlineData("@cmd")]
    public void Neutralizes_text_that_a_spreadsheet_would_run_as_a_formula(string customer)
    {
        var row = Lines(EarningsCsv.Build([Movement(customer: customer)], Zone))[1];

        Assert.DoesNotContain($";{customer};", row);
        Assert.Contains("'", row);
    }

    [Fact]
    public void Negative_amounts_are_not_treated_as_formulas()
    {
        var refund = Movement();
        refund.Kind = LedgerEntryKind.Refund;
        refund.Gross = -10000;
        refund.Commission = -1500;
        refund.Net = -8500;

        var row = Lines(EarningsCsv.Build([refund], Zone))[1];

        Assert.Contains(";Reembolso;", row);
        Assert.Contains(";-10000;-1500;-8500;", row);
    }
}

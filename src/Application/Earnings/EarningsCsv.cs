namespace Application.Earnings;

using System.Globalization;
using System.Text;
using Application.Time;
using Domain.Enums;

public static class EarningsCsv
{
    private const char Separator = ';';
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-AR");

    private static readonly string[] Header =
    [
        "Fecha", "Tipo", "Reserva", "Espacio", "Día de la reserva", "Horario",
        "Cliente", "Email", "Bruto", "Comisión", "Neto", "Nº de operación",
    ];

    public static string KindLabel(LedgerEntryKind kind) => kind switch
    {
        LedgerEntryKind.Sale => "Cobro",
        LedgerEntryKind.Refund => "Reembolso",
        LedgerEntryKind.Payout => "Liquidación",
        _ => kind.ToString(),
    };

    public static string Build(IEnumerable<EarningsMovement> movements, TimeZoneInfo zone)
    {
        var csv = new StringBuilder();
        csv.AppendLine(string.Join(Separator, Header.Select(Text)));

        foreach (var m in movements)
        {
            var start = m.StartTime is DateTime s ? AppTimeZone.ToLocal(s, zone) : (DateTime?)null;
            var end = m.EndTime is DateTime e ? AppTimeZone.ToLocal(e, zone) : (DateTime?)null;

            csv.AppendLine(string.Join(Separator,
                Text(AppTimeZone.ToLocal(m.OccurredAt, zone).ToString("dd/MM/yyyy HH:mm", Culture)),
                Text(KindLabel(m.Kind)),
                Text(m.ReservationId?.ToString(Culture)),
                Text(m.SpaceName),
                Text(start?.ToString("dd/MM/yyyy", Culture)),
                Text(start is null || end is null ? null : $"{start:HH:mm} a {end:HH:mm}"),
                Text(m.CustomerName),
                Text(m.CustomerEmail),
                Number(m.Gross),
                Number(m.Commission),
                Number(m.Net),
                Text(m.OperationId)));
        }

        return csv.ToString();
    }

    private static string Number(decimal value) => value.ToString("0.##", Culture);

    private static string Text(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        var safe = value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? $"'{value}" : value;
        return safe.IndexOfAny([Separator, '"', '\n', '\r']) >= 0
            ? $"\"{safe.Replace("\"", "\"\"")}\""
            : safe;
    }
}

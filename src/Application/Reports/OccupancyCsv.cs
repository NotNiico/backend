namespace Application.Reports;

using System.Globalization;
using System.Text;
using Application.DTOs.Reports;

public static class OccupancyCsv
{
    private const char Separator = ';';
    private static readonly CultureInfo Culture = CultureInfo.GetCultureInfo("es-AR");

    private static readonly string[] Header =
    [
        "Tipo", "Nombre", "Estado", "Unidad", "Disponible", "Reservado", "Ocupación (%)",
        "Reservas confirmadas", "Sin asistencia", "Cancelaciones",
    ];

    public static string Build(OccupancyReportDto report)
    {
        var csv = new StringBuilder();
        csv.AppendLine(string.Join(Separator, Header.Select(Text)));

        foreach (var space in report.Spaces) csv.AppendLine(Row("Espacio", space));
        foreach (var resource in report.Resources) csv.AppendLine(Row("Recurso", resource));

        return csv.ToString();
    }

    private static string Row(string kind, TargetOccupancyDto t) => string.Join(Separator,
        Text(kind),
        Text(t.Name),
        Text(t.IsActive ? "Activo" : "Inactivo"),
        Text(t.Unit == "days" ? "Días" : "Horas"),
        Number(t.Available),
        Number(t.Reserved),
        t.Occupancy is double occupancy ? Number(occupancy * 100) : string.Empty,
        t.Reservations.ToString(Culture),
        t.NoShows.ToString(Culture),
        t.Cancellations.ToString(Culture));

    private static string Number(double value) => value.ToString("0.#", Culture);

    private static string Text(string? value)
    {
        if (string.IsNullOrEmpty(value)) return string.Empty;

        var safe = value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? $"'{value}" : value;
        return safe.IndexOfAny([Separator, '"', '\n', '\r']) >= 0
            ? $"\"{safe.Replace("\"", "\"\"")}\""
            : safe;
    }
}

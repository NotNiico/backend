namespace Infrastructure.Services;

using System.Net;
using System.Text;
using Application.Emails;

public static class EmailTemplates
{
    private const string Background = "#F7F4EE";
    private const string Surface = "#FFFFFF";
    private const string Border = "#D9D1C4";
    private const string Ink = "#24221F";
    private const string Muted = "#6F685D";
    private const string FontFamily = "Manrope, -apple-system, 'Segoe UI', Arial, sans-serif";

    public static string Encode(string? text) => WebUtility.HtmlEncode(text ?? string.Empty);

    public static string Paragraph(string html) =>
        $"<p style=\"margin:0 0 14px;font-size:15px;line-height:23px;\">{html}</p>";

    public static string ReservationBlock(ReservationEmailDetails d, string amountLabel = "Monto")
    {
        var place = new StringBuilder()
            .Append("<strong>").Append(Encode(d.SpaceName)).Append("</strong><br>")
            .Append(Encode(d.OrganizationName));
        if (!string.IsNullOrWhiteSpace(d.Address))
            place.Append("<br>").Append(Encode(d.Address));

        var money = new StringBuilder()
            .Append(Encode(amountLabel)).Append(": <strong>").Append(Encode(d.AmountText)).Append("</strong>");
        if (!string.IsNullOrWhiteSpace(d.OperationId))
            money.Append("<br>Nº de operación: ").Append(Encode(d.OperationId));

        return Paragraph(place.ToString()) +
               Paragraph($"{Encode(d.DayText)}<br>{Encode(d.TimeText)}") +
               Paragraph(money.ToString());
    }

    public static string Render(string title, IEnumerable<string> paragraphs, (string Label, string Url)? button = null)
    {
        var html = new StringBuilder();
        html.Append("<!DOCTYPE html><html lang=\"es\"><body style=\"margin:0;padding:0;background:")
            .Append(Background).Append(";color:").Append(Ink).Append(";font-family:").Append(FontFamily).Append(";\">")
            .Append("<div style=\"max-width:560px;margin:0 auto;padding:32px 20px;\">")
            .Append("<p style=\"margin:0 0 20px;font-size:13px;line-height:18px;letter-spacing:1.6px;text-transform:uppercase;color:")
            .Append(Muted).Append(";\">Optimeet</p>")
            .Append("<div style=\"background:").Append(Surface).Append(";border:1px solid ").Append(Border)
            .Append(";border-radius:16px;padding:28px 24px;\">")
            .Append("<h1 style=\"margin:0 0 18px;font-size:24px;line-height:30px;font-weight:700;\">")
            .Append(Encode(title)).Append("</h1>");

        foreach (var paragraph in paragraphs)
            html.Append(paragraph);

        if (button is { } b)
            html.Append("<p style=\"margin:24px 0 0;\"><a href=\"").Append(Encode(b.Url))
                .Append("\" style=\"display:inline-block;background:").Append(Ink).Append(";color:").Append(Surface)
                .Append(";text-decoration:none;padding:12px 22px;border-radius:10px;font-weight:600;font-size:15px;line-height:20px;\">")
                .Append(Encode(b.Label)).Append("</a></p>");

        html.Append("</div>")
            .Append("<p style=\"margin:20px 0 0;font-size:12px;line-height:18px;color:").Append(Muted).Append(";\">")
            .Append("Este email se envió automáticamente desde Optimeet.</p>")
            .Append("</div></body></html>");

        return html.ToString();
    }
}

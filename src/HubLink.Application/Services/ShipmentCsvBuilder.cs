using System.Globalization;
using System.Text;
using HubLink.Application.Models;

namespace HubLink.Application.Services;

/// <summary>Builds CSV text (RFC 4180 style) from shipments. No file access here.</summary>
public static class ShipmentCsvBuilder
{
    public static readonly string[] Columns =
        { "TrackingNumber", "Origin", "Destination", "Status", "LastUpdatedUtc" };

    private const string NewLine = "\r\n";

    public static string Build(IEnumerable<Shipment> shipments)
    {
        var sb = new StringBuilder();
        sb.Append(string.Join(",", Columns)).Append(NewLine);

        foreach (var s in shipments)
        {
            sb.Append(Escape(s.TrackingNumber)).Append(',')
              .Append(Escape(s.Origin)).Append(',')
              .Append(Escape(s.Destination)).Append(',')
              .Append(Escape(s.Status.ToString())).Append(',')
              .Append(Escape(FormatTimestamp(s.LastUpdatedUtc))).Append(NewLine);
        }

        return sb.ToString();
    }

    private static string FormatTimestamp(DateTimeOffset value)
        => value.ToUniversalTime().ToString("yyyy-MM-dd'T'HH:mm:ss'Z'", CultureInfo.InvariantCulture);

    /// <summary>Quotes a value when it contains a comma, quotation mark or line break; doubles inner quotes.</summary>
    private static string Escape(string value)
    {
        if (value.IndexOfAny(new[] { ',', '"', '\r', '\n' }) < 0)
            return value;

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}

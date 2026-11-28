using System.Text.Json;
using HubLink.Application.Models;

namespace HubLink.Infrastructure.Api;

public sealed class InvalidShipmentResponseException : Exception
{
    public InvalidShipmentResponseException(string message, Exception? inner = null) : base(message, inner) { }
}

/// <summary>Turns the service's JSON into Shipment objects and rejects data that is unusable.</summary>
public static class ShipmentJsonParser
{
    public static IReadOnlyList<Shipment> Parse(string json)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(json);
        }
        catch (JsonException ex)
        {
            throw new InvalidShipmentResponseException("The response is not valid JSON.", ex);
        }

        using (document)
        {
            var root = document.RootElement;

            if (root.ValueKind != JsonValueKind.Object ||
                !root.TryGetProperty("shipments", out var array) ||
                array.ValueKind != JsonValueKind.Array)
            {
                throw new InvalidShipmentResponseException("The response does not contain a 'shipments' list.");
            }

            var outerBranch = OptionalText(root, "branchCode");
            var shipments = new List<Shipment>();
            var index = 0;

            foreach (var item in array.EnumerateArray())
            {
                index++;
                if (item.ValueKind != JsonValueKind.Object)
                    throw new InvalidShipmentResponseException($"Shipment #{index} is not a JSON object.");

                shipments.Add(new Shipment(
                    RequiredText(item, "trackingNumber", index),
                    OptionalText(item, "branchCode") ?? outerBranch ?? "",
                    RequiredText(item, "origin", index),
                    RequiredText(item, "destination", index),
                    ReadStatus(item, index),
                    ReadTimestamp(item, index)));
            }

            return shipments;
        }
    }

    private static string? OptionalText(JsonElement element, string name)
        => element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static string RequiredText(JsonElement element, string name, int index)
    {
        var value = OptionalText(element, name);
        if (string.IsNullOrWhiteSpace(value))
            throw new InvalidShipmentResponseException($"Shipment #{index} is missing '{name}'.");
        return value;
    }

    private static ShipmentStatus ReadStatus(JsonElement element, int index)
    {
        var text = RequiredText(element, "status", index);
        return text switch
        {
            "Pending" => ShipmentStatus.Pending,
            "InTransit" => ShipmentStatus.InTransit,
            "Delivered" => ShipmentStatus.Delivered,
            "Exception" => ShipmentStatus.Exception,
            _ => throw new InvalidShipmentResponseException($"Shipment #{index} has an unknown status '{text}'.")
        };
    }

    private static DateTimeOffset ReadTimestamp(JsonElement element, int index)
    {
        if (element.TryGetProperty("lastUpdatedUtc", out var value) &&
            value.ValueKind == JsonValueKind.String &&
            value.TryGetDateTimeOffset(out var timestamp))
        {
            return timestamp.ToUniversalTime();
        }

        throw new InvalidShipmentResponseException($"Shipment #{index} has a missing or invalid 'lastUpdatedUtc'.");
    }
}

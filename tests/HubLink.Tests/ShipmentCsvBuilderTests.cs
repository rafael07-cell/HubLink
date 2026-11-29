using HubLink.Application.Models;
using HubLink.Application.Services;

namespace HubLink.Tests;

public class ShipmentCsvBuilderTests
{
    private const string Header = "TrackingNumber,Origin,Destination,Status,LastUpdatedUtc";

    private static Shipment Make(string tracking, string origin, string destination, ShipmentStatus status, DateTimeOffset? updated = null)
        => new(tracking, "BR-001", origin, destination, status,
               updated ?? new DateTimeOffset(2026, 11, 10, 8, 30, 0, TimeSpan.Zero));

    private static string[] Lines(string csv) => csv.Split("\r\n", StringSplitOptions.RemoveEmptyEntries);

    [Fact]
    public void Build_StartsWithRequiredHeader_InOrder()
    {
        var csv = ShipmentCsvBuilder.Build(new[] { Make("HUB-1", "A", "B", ShipmentStatus.Pending) });

        Assert.Equal(Header, Lines(csv)[0]);
    }

    [Fact]
    public void Build_NoShipments_ReturnsHeaderOnly()
        => Assert.Equal(new[] { Header }, Lines(ShipmentCsvBuilder.Build(Array.Empty<Shipment>())));

    [Fact]
    public void Build_WritesOneRowPerShipment_InGivenOrder()
    {
        var csv = ShipmentCsvBuilder.Build(new[]
        {
            Make("HUB-1001", "Cagayan de Oro", "Valencia", ShipmentStatus.InTransit),
            Make("HUB-1005", "Manolo Fortich", "Valencia", ShipmentStatus.InTransit)
        });

        var lines = Lines(csv);

        Assert.Equal(3, lines.Length);
        Assert.Equal("HUB-1001,Cagayan de Oro,Valencia,InTransit,2026-11-10T08:30:00Z", lines[1]);
        Assert.StartsWith("HUB-1005,", lines[2]);
    }

    [Fact]
    public void Build_EscapesCommasAndQuotationMarks()
    {
        var csv = ShipmentCsvBuilder.Build(new[]
        {
            Make("HUB-1004", "Butuan, Agusan del Norte", "Depot \"North\"", ShipmentStatus.Exception,
                 new DateTimeOffset(2026, 11, 7, 9, 0, 0, TimeSpan.Zero))
        });

        Assert.Equal(
            "HUB-1004,\"Butuan, Agusan del Norte\",\"Depot \"\"North\"\"\",Exception,2026-11-07T09:00:00Z",
            Lines(csv)[1]);
    }

    [Fact]
    public void Build_PlainValues_AreNotQuoted()
    {
        var csv = ShipmentCsvBuilder.Build(new[] { Make("HUB-1", "Iligan", "Malaybalay", ShipmentStatus.Pending) });

        Assert.DoesNotContain("\"", csv);
    }

    [Fact]
    public void Build_QuotesValuesContainingLineBreaks()
    {
        var csv = ShipmentCsvBuilder.Build(new[] { Make("HUB-1", "Line1\nLine2", "B", ShipmentStatus.Pending) });

        Assert.Contains("\"Line1\nLine2\"", csv);
    }

    [Fact]
    public void Build_WritesTimestampAsUtc_EvenWhenInputHasAnOffset()
    {
        var local = new DateTimeOffset(2026, 11, 10, 16, 30, 0, TimeSpan.FromHours(8));

        var csv = ShipmentCsvBuilder.Build(new[] { Make("HUB-1", "A", "B", ShipmentStatus.Delivered, local) });

        Assert.EndsWith(",Delivered,2026-11-10T08:30:00Z", Lines(csv)[1]);
    }
}

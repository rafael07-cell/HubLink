using HubLink.Application.Models;
using HubLink.Infrastructure.Api;

namespace HubLink.Tests;

public class ShipmentJsonParserTests
{
    [Fact]
    public void Parse_ValidResponse_MapsEveryField()
    {
        var json = """
        {
          "branchCode": "BR-001",
          "shipments": [
            {
              "trackingNumber": "HUB-1001",
              "branchCode": "BR-001",
              "origin": "Hub, \"North\" Yard",
              "destination": "Valencia",
              "status": "InTransit",
              "lastUpdatedUtc": "2026-11-10T08:30:00Z"
            }
          ]
        }
        """;

        var list = ShipmentJsonParser.Parse(json);

        var s = Assert.Single(list);
        Assert.Equal("HUB-1001", s.TrackingNumber);
        Assert.Equal("BR-001", s.BranchCode);
        Assert.Equal("Hub, \"North\" Yard", s.Origin);
        Assert.Equal("Valencia", s.Destination);
        Assert.Equal(ShipmentStatus.InTransit, s.Status);
        Assert.Equal(new DateTimeOffset(2026, 11, 10, 8, 30, 0, TimeSpan.Zero), s.LastUpdatedUtc);
    }

    [Fact]
    public void Parse_EmptyShipmentsArray_ReturnsEmptyList()
    {
        var list = ShipmentJsonParser.Parse("""{ "branchCode": "BR-999", "shipments": [] }""");

        Assert.Empty(list);
    }

    [Fact]
    public void Parse_MissingShipmentsProperty_IsRejected()
        => Assert.Throws<InvalidShipmentResponseException>(
            () => ShipmentJsonParser.Parse("""{ "branchCode": "BR-001" }"""));

    [Fact]
    public void Parse_UnknownStatus_IsRejected()
    {
        var json = """
        { "shipments": [ { "trackingNumber": "HUB-1", "origin": "A", "destination": "B", "status": "Lost", "lastUpdatedUtc": "2026-11-10T08:30:00Z" } ] }
        """;

        Assert.Throws<InvalidShipmentResponseException>(() => ShipmentJsonParser.Parse(json));
    }

    [Fact]
    public void Parse_MissingTrackingNumber_IsRejected()
    {
        var json = """
        { "shipments": [ { "origin": "A", "destination": "B", "status": "Pending", "lastUpdatedUtc": "2026-11-10T08:30:00Z" } ] }
        """;

        Assert.Throws<InvalidShipmentResponseException>(() => ShipmentJsonParser.Parse(json));
    }

    [Fact]
    public void Parse_IncompleteJson_IsRejected()
        => Assert.Throws<InvalidShipmentResponseException>(
            () => ShipmentJsonParser.Parse("""{ "branchCode": "BR-001", "shipments": [ { "trackingNumber": "HUB-1""" ));
}

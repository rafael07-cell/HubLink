using HubLink.Application.Models;
using HubLink.Application.Services;

namespace HubLink.Tests;

public class ShipmentQueryTests
{
    private static Shipment Make(string tracking, ShipmentStatus status)
        => new(tracking, "BR-001", "Origin", "Destination", status, DateTimeOffset.UnixEpoch);

    // Same distribution as BR-001: Pending 1, InTransit 2, Delivered 1, Exception 1.
    private static List<Shipment> Branch001() => new()
    {
        Make("HUB-1001", ShipmentStatus.InTransit),
        Make("HUB-1002", ShipmentStatus.Pending),
        Make("HUB-1003", ShipmentStatus.Exception),
        Make("HUB-1004", ShipmentStatus.Delivered),
        Make("HUB-1005", ShipmentStatus.InTransit)
    };

    [Fact]
    public void Summarize_CountsEveryStatus()
    {
        var summary = ShipmentQuery.Summarize(Branch001());

        Assert.Equal(5, summary.TotalCount);
        Assert.Equal(1, summary.PendingCount);
        Assert.Equal(2, summary.InTransitCount);
        Assert.Equal(1, summary.DeliveredCount);
        Assert.Equal(1, summary.ExceptionCount);
    }

    [Fact]
    public void Summarize_EmptyList_IsAllZeros()
        => Assert.Equal(ShipmentSummary.Empty, ShipmentQuery.Summarize(new List<Shipment>()));

    [Fact]
    public void Filter_NullStatus_ReturnsEverything()
        => Assert.Equal(5, ShipmentQuery.Filter(Branch001(), null).Count);

    [Fact]
    public void Filter_ByStatus_ReturnsOnlyMatches()
    {
        var result = ShipmentQuery.Filter(Branch001(), ShipmentStatus.InTransit);

        Assert.Equal(2, result.Count);
        Assert.All(result, s => Assert.Equal(ShipmentStatus.InTransit, s.Status));
    }

    [Fact]
    public void Filter_StatusWithNoMatches_ReturnsEmpty()
        => Assert.Empty(ShipmentQuery.Filter(new List<Shipment> { Make("HUB-1", ShipmentStatus.Pending) }, ShipmentStatus.Delivered));

    [Fact]
    public void Filter_KeepsOriginalOrder_AndDoesNotChangeSummary()
    {
        var all = Branch001();

        var filtered = ShipmentQuery.Filter(all, ShipmentStatus.InTransit);

        Assert.Equal(new[] { "HUB-1001", "HUB-1005" }, filtered.Select(s => s.TrackingNumber));
        Assert.Equal(5, ShipmentQuery.Summarize(all).TotalCount);
    }
}

using HubLink.Application.Models;

namespace HubLink.Application.Services;

/// <summary>Filtering and summarizing of retrieved shipments. No UI and no HTTP here.</summary>
public static class ShipmentQuery
{
    /// <summary>Returns the shipments with the given status, or all of them when status is null.</summary>
    public static IReadOnlyList<Shipment> Filter(IEnumerable<Shipment> shipments, ShipmentStatus? status)
        => status is null
            ? shipments.ToList()
            : shipments.Where(s => s.Status == status.Value).ToList();

    /// <summary>Counts every retrieved shipment, independent of any active filter.</summary>
    public static ShipmentSummary Summarize(IEnumerable<Shipment> shipments)
    {
        var list = shipments.ToList();
        return new ShipmentSummary(
            list.Count,
            list.Count(s => s.Status == ShipmentStatus.Pending),
            list.Count(s => s.Status == ShipmentStatus.InTransit),
            list.Count(s => s.Status == ShipmentStatus.Delivered),
            list.Count(s => s.Status == ShipmentStatus.Exception));
    }
}

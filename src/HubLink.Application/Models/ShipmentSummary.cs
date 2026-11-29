namespace HubLink.Application.Models;

public sealed record ShipmentSummary(
    int TotalCount,
    int PendingCount,
    int InTransitCount,
    int DeliveredCount,
    int ExceptionCount)
{
    public static readonly ShipmentSummary Empty = new(0, 0, 0, 0, 0);
}

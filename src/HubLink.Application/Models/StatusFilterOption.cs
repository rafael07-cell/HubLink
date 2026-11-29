namespace HubLink.Application.Models;

/// <summary>One entry of the status filter. A null Status means "show every status".</summary>
public sealed record StatusFilterOption(string Label, ShipmentStatus? Status)
{
    public static readonly IReadOnlyList<StatusFilterOption> Options = new StatusFilterOption[]
    {
        new("All statuses", null),
        new("Pending", ShipmentStatus.Pending),
        new("In transit", ShipmentStatus.InTransit),
        new("Delivered", ShipmentStatus.Delivered),
        new("Exception", ShipmentStatus.Exception)
    };
}

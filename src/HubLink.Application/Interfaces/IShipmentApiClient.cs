using HubLink.Application.Models;

namespace HubLink.Application.Interfaces;

public interface IShipmentApiClient
{
    /// <summary>Retrieves shipments for the configured branch. Expected failures are returned, not thrown.</summary>
    Task<ShipmentFetchResult> GetShipmentsAsync(CancellationToken cancellationToken = default);
}

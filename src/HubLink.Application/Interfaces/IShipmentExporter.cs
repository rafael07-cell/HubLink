using HubLink.Application.Models;

namespace HubLink.Application.Interfaces;

public interface IShipmentExporter
{
    /// <summary>Writes the given shipments to a CSV file. Expected failures are returned, not thrown.</summary>
    Task<ExportResult> ExportAsync(string filePath, IReadOnlyList<Shipment> shipments, CancellationToken cancellationToken = default);
}

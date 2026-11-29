using System.Text;
using HubLink.Application.Interfaces;
using HubLink.Application.Models;
using HubLink.Application.Services;

namespace HubLink.Infrastructure.Export;

public sealed class CsvFileExporter : IShipmentExporter
{
    public async Task<ExportResult> ExportAsync(
        string filePath, IReadOnlyList<Shipment> shipments, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return ExportResult.Failure("No file was chosen, so nothing was exported.");

        if (shipments.Count == 0)
            return ExportResult.Failure("There are no shipments to export.");

        try
        {
            var csv = ShipmentCsvBuilder.Build(shipments);
            await File.WriteAllTextAsync(filePath, csv, new UTF8Encoding(false), cancellationToken);
            return ExportResult.Success($"Exported {shipments.Count} shipment(s) to {filePath}");
        }
        catch (UnauthorizedAccessException)
        {
            return ExportResult.Failure(
                $"HubLink is not allowed to write to '{filePath}'. Choose another folder or file name.");
        }
        catch (DirectoryNotFoundException)
        {
            return ExportResult.Failure($"The folder for '{filePath}' does not exist. Choose another location.");
        }
        catch (IOException ex)
        {
            return ExportResult.Failure(
                $"The file could not be written. It may be open in another program. ({ex.Message})");
        }
        catch (Exception ex) when (ex is ArgumentException or NotSupportedException)
        {
            return ExportResult.Failure($"'{filePath}' is not a valid file path.");
        }
    }
}

using HubLink.Application.Models;
using HubLink.Infrastructure.Export;

namespace HubLink.Tests;

public class CsvFileExporterTests
{
    private static List<Shipment> Sample() => new()
    {
        new("HUB-1004", "BR-001", "Butuan, Agusan del Norte", "Depot \"North\"", ShipmentStatus.Exception,
            new DateTimeOffset(2026, 11, 7, 9, 0, 0, TimeSpan.Zero))
    };

    [Fact]
    public async Task Export_WritesFileWithHeaderAndRows()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(dir.FullName, "out.csv");

            var result = await new CsvFileExporter().ExportAsync(path, Sample());

            Assert.True(result.IsSuccess);
            var lines = File.ReadAllLines(path);
            Assert.Equal("TrackingNumber,Origin,Destination,Status,LastUpdatedUtc", lines[0]);
            Assert.Equal("HUB-1004,\"Butuan, Agusan del Norte\",\"Depot \"\"North\"\"\",Exception,2026-11-07T09:00:00Z", lines[1]);
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public async Task Export_NoShipments_IsRefused_AndCreatesNoFile()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(dir.FullName, "out.csv");

            var result = await new CsvFileExporter().ExportAsync(path, new List<Shipment>());

            Assert.False(result.IsSuccess);
            Assert.False(File.Exists(path));
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public async Task Export_MissingFolder_ReturnsFailure_InsteadOfThrowing()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"), "out.csv");

        var result = await new CsvFileExporter().ExportAsync(path, Sample());

        Assert.False(result.IsSuccess);
        Assert.Contains("does not exist", result.Message);
    }

    [Fact]
    public async Task Export_LockedFile_ReturnsFailure_InsteadOfThrowing()
    {
        var dir = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(dir.FullName, "locked.csv");
            using var held = new FileStream(path, FileMode.Create, FileAccess.ReadWrite, FileShare.None);

            var result = await new CsvFileExporter().ExportAsync(path, Sample());

            Assert.False(result.IsSuccess);
            Assert.Contains("could not be written", result.Message);
        }
        finally { dir.Delete(true); }
    }
}

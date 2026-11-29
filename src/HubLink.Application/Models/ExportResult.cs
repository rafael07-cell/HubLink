namespace HubLink.Application.Models;

public sealed record ExportResult(bool IsSuccess, string Message)
{
    public static ExportResult Success(string message) => new(true, message);
    public static ExportResult Failure(string message) => new(false, message);
}

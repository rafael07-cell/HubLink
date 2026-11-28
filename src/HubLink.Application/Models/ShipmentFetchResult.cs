namespace HubLink.Application.Models;

public enum FetchOutcome
{
    Success,
    ConfigurationError,
    Unreachable,
    Timeout,
    HttpError,
    InvalidResponse
}

/// <summary>
/// The result of one retrieval. A successful result may legitimately contain zero shipments;
/// every failure has an understandable message and never carries shipments.
/// </summary>
public sealed record ShipmentFetchResult(
    FetchOutcome Outcome,
    IReadOnlyList<Shipment> Shipments,
    string? ErrorMessage = null,
    int? HttpStatusCode = null)
{
    public bool IsSuccess => Outcome == FetchOutcome.Success;
    public bool IsEmpty => IsSuccess && Shipments.Count == 0;

    public static ShipmentFetchResult Success(IReadOnlyList<Shipment> shipments)
        => new(FetchOutcome.Success, shipments);

    public static ShipmentFetchResult Failure(FetchOutcome outcome, string message, int? httpStatusCode = null)
        => new(outcome, Array.Empty<Shipment>(), message, httpStatusCode);
}

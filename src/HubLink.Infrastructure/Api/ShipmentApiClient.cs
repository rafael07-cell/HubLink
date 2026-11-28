using System.Text.Json;
using HubLink.Application.Configuration;
using HubLink.Application.Interfaces;
using HubLink.Application.Models;

namespace HubLink.Infrastructure.Api;

public sealed class ShipmentApiClient : IShipmentApiClient
{
    private readonly HttpClient _http;
    private readonly HubLinkSettings _settings;

    public ShipmentApiClient(HttpClient http, HubLinkSettings settings)
    {
        _http = http;
        _settings = settings;
    }

    public async Task<ShipmentFetchResult> GetShipmentsAsync(CancellationToken cancellationToken = default)
    {
        Uri uri;
        try
        {
            uri = _settings.BuildShipmentsUri();
        }
        catch (InvalidOperationException ex)
        {
            return ShipmentFetchResult.Failure(FetchOutcome.ConfigurationError, "Invalid configuration: " + ex.Message);
        }

        var seconds = Math.Max(1, _settings.TimeoutSeconds);
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutCts.CancelAfter(TimeSpan.FromSeconds(seconds));

        try
        {
            using var response = await _http.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token);
            var body = await response.Content.ReadAsStringAsync(timeoutCts.Token);

            if (!response.IsSuccessStatusCode)
            {
                var code = (int)response.StatusCode;
                var detail = TryReadError(body);
                var message = $"The shipment service returned an error (HTTP {code} {response.StatusCode})"
                              + (detail is null ? "." : $": {detail}");
                return ShipmentFetchResult.Failure(FetchOutcome.HttpError, message, code);
            }

            try
            {
                return ShipmentFetchResult.Success(ShipmentJsonParser.Parse(body));
            }
            catch (InvalidShipmentResponseException ex)
            {
                return ShipmentFetchResult.Failure(
                    FetchOutcome.InvalidResponse,
                    $"The service replied, but the data could not be understood: {ex.Message}");
            }
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return ShipmentFetchResult.Failure(
                FetchOutcome.Timeout,
                $"The shipment service did not respond within {seconds} seconds.");
        }
        catch (HttpRequestException)
        {
            return ShipmentFetchResult.Failure(
                FetchOutcome.Unreachable,
                $"Could not reach the shipment service at {_settings.BaseUrl}. Make sure it is running and the address is correct.");
        }
    }

    private static string? TryReadError(string body)
    {
        try
        {
            using var document = JsonDocument.Parse(body);
            if (document.RootElement.ValueKind == JsonValueKind.Object &&
                document.RootElement.TryGetProperty("error", out var error) &&
                error.ValueKind == JsonValueKind.String)
            {
                return error.GetString();
            }
        }
        catch (JsonException)
        {
            // Not JSON: fall back to the status line only.
        }
        return null;
    }
}

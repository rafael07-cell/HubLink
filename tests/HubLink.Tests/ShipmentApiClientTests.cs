using System.Net;
using System.Text;
using HubLink.Application.Configuration;
using HubLink.Application.Models;
using HubLink.Infrastructure.Api;

namespace HubLink.Tests;

public class ShipmentApiClientTests
{
    private const string ValidJson = """
    { "branchCode": "BR-001", "shipments": [
      { "trackingNumber": "HUB-1001", "branchCode": "BR-001", "origin": "A", "destination": "B", "status": "Pending", "lastUpdatedUtc": "2026-11-10T08:30:00Z" },
      { "trackingNumber": "HUB-1002", "branchCode": "BR-001", "origin": "C", "destination": "D", "status": "Delivered", "lastUpdatedUtc": "2026-11-10T09:00:00Z" } ] }
    """;

    private sealed class StubHandler : HttpMessageHandler
    {
        private readonly Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> _send;
        public Uri? LastUri { get; private set; }

        public StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) => _send = send;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastUri = request.RequestUri;
            return _send(request, cancellationToken);
        }
    }

    private static HttpResponseMessage Json(HttpStatusCode code, string body)
        => new(code) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    private static ShipmentApiClient ClientFor(StubHandler handler, int timeoutSeconds = 15, string branch = "BR-001")
        => new(new HttpClient(handler) { Timeout = System.Threading.Timeout.InfiniteTimeSpan },
               new HubLinkSettings { TimeoutSeconds = timeoutSeconds, BranchCode = branch });

    [Fact]
    public async Task Success_ReturnsParsedShipments_AndRequestsConfiguredBranch()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(Json(HttpStatusCode.OK, ValidJson)));

        var result = await ClientFor(handler, branch: "BR-002").GetShipmentsAsync();

        Assert.True(result.IsSuccess);
        Assert.Equal(2, result.Shipments.Count);
        Assert.Equal(ShipmentStatus.Delivered, result.Shipments[1].Status);
        Assert.Equal("http://127.0.0.1:5080/api/shipments?branchCode=BR-002", handler.LastUri!.ToString());
    }

    [Fact]
    public async Task EmptySuccess_IsNotAFailure()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(Json(HttpStatusCode.OK, """{ "branchCode": "BR-999", "shipments": [] }""")));

        var result = await ClientFor(handler).GetShipmentsAsync();

        Assert.True(result.IsSuccess);
        Assert.True(result.IsEmpty);
        Assert.Null(result.ErrorMessage);
    }

    [Fact]
    public async Task Http400_IsReportedAsHttpError_WithServiceMessage()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(Json(HttpStatusCode.BadRequest, """{"error":"Simulated bad request."}""")));

        var result = await ClientFor(handler).GetShipmentsAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(FetchOutcome.HttpError, result.Outcome);
        Assert.Equal(400, result.HttpStatusCode);
        Assert.Contains("Simulated bad request.", result.ErrorMessage);
        Assert.Empty(result.Shipments);
    }

    [Fact]
    public async Task Http500_IsReportedAsHttpError()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(Json(HttpStatusCode.InternalServerError, """{"error":"Simulated server error."}""")));

        var result = await ClientFor(handler).GetShipmentsAsync();

        Assert.Equal(FetchOutcome.HttpError, result.Outcome);
        Assert.Equal(500, result.HttpStatusCode);
    }

    [Fact]
    public async Task InvalidJsonWithHttp200_IsReportedAsInvalidResponse()
    {
        var handler = new StubHandler((_, _) => Task.FromResult(Json(HttpStatusCode.OK, """{ "branchCode": "BR-001", "shipments": [ { "trackingNumber": "HUB-1""")));

        var result = await ClientFor(handler).GetShipmentsAsync();

        Assert.False(result.IsSuccess);
        Assert.Equal(FetchOutcome.InvalidResponse, result.Outcome);
    }

    [Fact]
    public async Task ConnectionFailure_IsReportedAsUnreachable()
    {
        var handler = new StubHandler((_, _) => Task.FromException<HttpResponseMessage>(new HttpRequestException("connection refused")));

        var result = await ClientFor(handler).GetShipmentsAsync();

        Assert.Equal(FetchOutcome.Unreachable, result.Outcome);
        Assert.Contains("Could not reach", result.ErrorMessage);
    }

    [Fact]
    public async Task SlowResponse_IsReportedAsTimeout()
    {
        var handler = new StubHandler(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(10), ct);
            return Json(HttpStatusCode.OK, ValidJson);
        });

        var result = await ClientFor(handler, timeoutSeconds: 1).GetShipmentsAsync();

        Assert.Equal(FetchOutcome.Timeout, result.Outcome);
        Assert.Contains("did not respond", result.ErrorMessage);
    }

    [Fact]
    public async Task CallerCancellation_IsNotReportedAsTimeout()
    {
        var handler = new StubHandler(async (_, ct) =>
        {
            await Task.Delay(TimeSpan.FromSeconds(10), ct);
            return Json(HttpStatusCode.OK, ValidJson);
        });
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(100));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => ClientFor(handler, timeoutSeconds: 30).GetShipmentsAsync(cts.Token));
    }
}

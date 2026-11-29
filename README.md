# HubLink - Shipment Tracker

HubLink is a desktop client for ITSD81 Performance Task 5 (C#/.NET, Avalonia UI, MVVM). It retrieves shipment information for one branch from the instructor-provided REST API, shows it with a status filter and an operational summary, handles service failures, and exports the displayed shipments to CSV. It is read-only: it never creates, edits or deletes shipments.

## Requirements

- Windows 64-bit
- .NET SDK 10 (the projects target `net10.0`)
- The instructor's local service package `HubLink-PT5-Local-Server-Windows-x64.zip` (not part of this repository)

## 1. Start the shipment service

1. Extract the **entire** ZIP to a folder outside this repository.
2. Double-click `Start-HubLink.cmd` and keep its window open while using HubLink.
3. Check `http://127.0.0.1:5080/api/shipments?branchCode=BR-001` in a browser. It should show 5 shipments.

If port 5080 is busy, use `Start-HubLink-5081.cmd` and change `5080` to `5081` in the settings below.

## 2. Configure the service address and branch

Settings live in `HubLink.Desktop/appsettings.json` (copied next to the executable on build):

```json
{
  "HubLink": {
    "BaseUrl": "http://127.0.0.1:5080",
    "ShipmentsPath": "/api/shipments",
    "BranchCode": "BR-001",
    "ExtraQuery": "",
    "TimeoutSeconds": 15
  }
}
```

Each value can be overridden with an environment variable, without touching any code:

| Setting | Environment variable |
|---|---|
| BaseUrl | `HUBLINK_BASE_URL` |
| ShipmentsPath | `HUBLINK_SHIPMENTS_PATH` |
| BranchCode | `HUBLINK_BRANCH_CODE` |
| ExtraQuery | `HUBLINK_EXTRA_QUERY` |
| TimeoutSeconds | `HUBLINK_TIMEOUT_SECONDS` |

Available branches: `BR-001`, `BR-002`, `BR-003` (`BR-999` returns an empty result).

## 3. Restore, build and run

```powershell
dotnet restore HubLink.slnx
dotnet build HubLink.slnx
dotnet run --project HubLink.Desktop
```

The app loads shipments when it opens. Use **Refresh** (or **Retry** after an error) to load again, the **Status** dropdown to filter, and **Export CSV** to save the displayed shipments.

## 4. Automated tests

```powershell
dotnet test tests\HubLink.Tests
```

The tests cover JSON parsing, the HTTP client (success, empty, HTTP 400/500, invalid JSON, unreachable, timeout) using a fake HTTP layer, URL/configuration building, filtering and summary counts, CSV building and escaping, and file-export failures. They do not need the service to be running.

## 5. Trying the failure scenarios

The instructor's test endpoint can be used by setting environment variables for one PowerShell window:

```powershell
$env:HUBLINK_SHIPMENTS_PATH = "/api/test/shipments"
$env:HUBLINK_EXTRA_QUERY = "mode=server-error"   # also: empty, bad-request, invalid-json, delay
dotnet run --project HubLink.Desktop
```

For `mode=delay`, also set `$env:HUBLINK_TIMEOUT_SECONDS = "3"`. To test an unreachable service, close the service window and press Refresh. Restore normal settings afterwards:

```powershell
Remove-Item Env:HUBLINK_SHIPMENTS_PATH, Env:HUBLINK_EXTRA_QUERY, Env:HUBLINK_TIMEOUT_SECONDS -ErrorAction SilentlyContinue
```

## 6. CSV export

- **Export CSV** writes exactly the shipments currently displayed, so it follows the active status filter.
- Columns, in order: `TrackingNumber, Origin, Destination, Status, LastUpdatedUtc`, with a header row.
- Values containing commas, quotation marks or line breaks are quoted, and inner quotes are doubled.
- `LastUpdatedUtc` is ISO 8601 UTC (for example `2026-11-10T08:30:00Z`). The file is UTF-8 without a byte-order mark.
- If nothing is displayed, the app says so and does not create a file. Cancelling and write failures also produce messages.
- Sample produced by the app from the provided API (BR-001, all statuses): `samples/hublink-br001-export-sample.csv`.

## Project structure

```
HubLink.slnx
HubLink.Desktop/            Avalonia views, ViewModels, dialog service, appsettings.json
src/HubLink.Application/    Models, settings, interfaces, filtering/summary, CSV builder
src/HubLink.Infrastructure/ HttpClient API client, JSON parser, settings loader, CSV file exporter
tests/HubLink.Tests/        Automated tests
samples/                    CSV export sample
docs/VERIFICATION.md        Verification checklist
```

HTTP communication and JSON interpretation live in the Infrastructure project, the Views only bind to ViewModels, and the ViewModel depends on interfaces.

## Verification

See [docs/VERIFICATION.md](docs/VERIFICATION.md).

## Team

- Rafael Sofian O. Guipetacio
- Deniel Bern M. Miasco

## AI assistance acknowledgement

Claude (Anthropic's AI assistant) was used during development for drafting source code, tests and documentation, and for troubleshooting. The team reviewed, ran and tested the application, collected the verification evidence, and is responsible for the submitted work.

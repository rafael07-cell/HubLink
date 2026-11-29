# HubLink - Verification Checklist

Service used: instructor's local HubLink service on `http://127.0.0.1:5080`, branch `BR-001`.
Automated tests: 35 tests, all passing (`dotnet test tests\HubLink.Tests`).
Screenshots (optional supporting evidence) are kept in `docs/evidence/`.

| ID | Scenario | Status | How it was checked | Result |
|---|---|---|---|---|
| AC-01 | Retrieve shipments for a configured branch | Verified | Ran the app against the local service; the Request URL shown in the app is the configured address and branch. Unit tests also check the exact request URL with a fake HTTP handler. | 5 shipments displayed with tracking number, origin, destination, status and last updated time. |
| AC-02 | Status filters | Verified | Selected "In transit" in the app; "All statuses" restoring the full list is covered by unit tests (`ShipmentQueryTests`). | Only HUB-1001 and HUB-1005 shown ("Showing 2 of 5"). |
| AC-03 | Operational summary | Verified | Compared the summary cards with the displayed records, with and without a filter. | Total 5, Pending 1, In transit 2, Delivered 1, Exception 1; the counts stay the same while the filter changes the list. |
| AC-04 | Refresh with loading indication | Verified | Used `mode=delay` to hold the request, and refreshed against the normal endpoint. | Progress bar and "Loading shipments..." appear, Refresh is disabled during the request, the window stays responsive, and a successful refresh shows "Loaded 5 shipment(s) at <time>". |
| AC-05 | Unavailable service, timeout, HTTP error | Verified | Stopped the service window; used `mode=delay` with a 3 second timeout; used `mode=server-error`. HTTP 400 and 500 are also covered by unit tests. | Understandable red messages, no false success, button changes to Retry. After a failed refresh the old list stays visible under a "previously loaded data" banner. Retrying after restarting the service loads fresh data and clears the banner. |
| AC-06 | Empty and invalid responses | Verified | Used `mode=empty` and `mode=invalid-json`. | Empty reply shows "no shipments for this branch" without an error; invalid JSON shows "the data could not be understood". |
| AC-07 | Export with an active filter | Verified | Exported with "In transit" selected and opened the file in Notepad; exported all statuses and checked the quoting of HUB-1004. | Filtered file has the header plus exactly HUB-1001 and HUB-1005; the full export has 5 rows with `"Butuan, Agusan del Norte"` and `"Depot ""North"""` correctly escaped. Sample: `samples/hublink-br001-export-sample.csv`. |
| AC-08 | Export that cannot be completed | Verified | Exported to a file held open by another process; also exported with nothing displayed (`mode=empty`) and cancelled the dialog. A missing folder is covered by a unit test. | Red "file could not be written" message with no success claim; "no shipments to export" without opening a dialog; "Export cancelled. No file was created." |

## Incomplete or not manually exercised

- HTTP 400 was verified by automated test only, not through the running app.
- No other scenarios are incomplete.

## Evidence files

Optional screenshots in `docs/evidence/`, one per scenario above (normal load, filter, loading, timeout, unreachable, previously loaded banner, retry, HTTP 500, invalid JSON, empty, filtered export, cancelled export, nothing to export, export failure).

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

## Evidence

Note: the HTTP 500 and invalid JSON screenshots were captured with an earlier build of the same API client (unchanged in the final app); automated tests cover both cases against the final code.

### AC-01 and AC-03: normal load and summary (5 shipments)

![AC-01 and AC-03: normal load and summary (5 shipments)](evidence/AC-01-normal-load.png)

### AC-02: In transit filter

![AC-02: In transit filter](evidence/AC-02-filter-in-transit.png)

### AC-04: loading indicator, Refresh disabled

![AC-04: loading indicator, Refresh disabled](evidence/AC-04-loading.png)

### AC-05: request timeout

![AC-05: request timeout](evidence/AC-05-timeout.png)

### AC-05: service unreachable

![AC-05: service unreachable](evidence/AC-05-unreachable.png)

### AC-05: failed refresh with previously loaded data

![AC-05: failed refresh with previously loaded data](evidence/AC-05-previous-data-banner.png)

### AC-05: successful retry

![AC-05: successful retry](evidence/AC-05-retry-success.png)

### AC-05: HTTP 500 response

![AC-05: HTTP 500 response](evidence/AC-05-http-500.png)

### AC-06: invalid JSON response

![AC-06: invalid JSON response](evidence/AC-06-invalid-json.png)

### AC-06: valid empty response

![AC-06: valid empty response](evidence/AC-06-empty-result.png)

### AC-07: full CSV export (HUB-1004 escaping)

![AC-07: full CSV export (HUB-1004 escaping)](evidence/AC-07-full-export-file.png)

### AC-07: CSV export with In transit filter

![AC-07: CSV export with In transit filter](evidence/AC-07-filtered-export-file.png)

### AC-08: export cancelled

![AC-08: export cancelled](evidence/AC-08-export-cancelled.png)

### AC-08: nothing to export

![AC-08: nothing to export](evidence/AC-08-nothing-to-export.png)

### AC-08: export failure (file in use)

![AC-08: export failure (file in use)](evidence/AC-08-export-failure.png)



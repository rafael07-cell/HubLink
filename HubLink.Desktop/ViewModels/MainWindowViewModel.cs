using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HubLink.Application.Configuration;
using HubLink.Application.Interfaces;
using HubLink.Application.Models;
using HubLink.Application.Services;
using HubLink.Desktop.Services;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;

namespace HubLink.Desktop.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly IShipmentApiClient _client;
    private readonly IShipmentExporter _exporter;
    private readonly IFileSaveDialogService _saveDialog;

    // Everything retrieved from the last SUCCESSFUL request (the summary and the filter work on this).
    private IReadOnlyList<Shipment> _retrieved = Array.Empty<Shipment>();
    private DateTime _lastLoadedLocal;

    public string Endpoint { get; }
    public string Branch { get; }
    public IReadOnlyList<StatusFilterOption> FilterOptions => StatusFilterOption.Options;

    /// <summary>The shipments currently visible (after the status filter). The CSV export uses exactly this list.</summary>
    public ObservableCollection<Shipment> VisibleShipments { get; } = new();

    [ObservableProperty]
    private StatusFilterOption selectedFilter = StatusFilterOption.Options[0];

    [ObservableProperty]
    private ShipmentSummary summary = ShipmentSummary.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    private bool isBusy;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(RefreshCommand))]
    [NotifyCanExecuteChangedFor(nameof(ExportCommand))]
    private bool isExporting;

    [ObservableProperty]
    private string infoMessage = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasError))]
    [NotifyPropertyChangedFor(nameof(RefreshButtonText))]
    private string errorMessage = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowExportInfo))]
    [NotifyPropertyChangedFor(nameof(ShowExportError))]
    private string exportMessage = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowExportInfo))]
    [NotifyPropertyChangedFor(nameof(ShowExportError))]
    private bool exportIsError;

    [ObservableProperty]
    private bool isShowingPreviousData;

    [ObservableProperty]
    private string previousDataNotice = "";

    [ObservableProperty]
    private bool isEmptyResult;

    [ObservableProperty]
    private bool hasNoMatches;

    [ObservableProperty]
    private string countText = "";

    public bool HasError => ErrorMessage.Length > 0;
    public string RefreshButtonText => HasError ? "Retry" : "Refresh";
    public bool ShowExportInfo => ExportMessage.Length > 0 && !ExportIsError;
    public bool ShowExportError => ExportMessage.Length > 0 && ExportIsError;

    public MainWindowViewModel(
        HubLinkSettings settings,
        IShipmentApiClient client,
        IShipmentExporter exporter,
        IFileSaveDialogService saveDialog)
    {
        _client = client;
        _exporter = exporter;
        _saveDialog = saveDialog;
        Branch = settings.BranchCode;
        try
        {
            Endpoint = settings.BuildShipmentsUri().ToString();
        }
        catch (InvalidOperationException ex)
        {
            Endpoint = "Invalid configuration: " + ex.Message;
        }
    }

    partial void OnSelectedFilterChanged(StatusFilterOption value) => ApplyFilter();

    private void ApplyFilter()
    {
        var visible = ShipmentQuery.Filter(_retrieved, SelectedFilter.Status);

        VisibleShipments.Clear();
        foreach (var shipment in visible)
            VisibleShipments.Add(shipment);

        HasNoMatches = _retrieved.Count > 0 && visible.Count == 0;
        CountText = _retrieved.Count == 0
            ? ""
            : $"Showing {visible.Count} of {_retrieved.Count} shipment(s)";
    }

    private bool CanRefresh() => !IsBusy && !IsExporting;

    [RelayCommand(CanExecute = nameof(CanRefresh))]
    private async Task RefreshAsync()
    {
        IsBusy = true;
        ErrorMessage = "";
        ExportMessage = "";
        InfoMessage = "Loading shipments...";

        try
        {
            var result = await _client.GetShipmentsAsync();

            if (result.IsSuccess)
            {
                _retrieved = result.Shipments;
                _lastLoadedLocal = DateTime.Now;

                Summary = ShipmentQuery.Summarize(_retrieved);
                IsShowingPreviousData = false;
                PreviousDataNotice = "";
                IsEmptyResult = result.IsEmpty;
                ApplyFilter();

                InfoMessage = result.IsEmpty
                    ? "The service replied successfully, but there are no shipments for this branch."
                    : $"Loaded {result.Shipments.Count} shipment(s) at {_lastLoadedLocal:HH:mm:ss}.";
            }
            else
            {
                ShowFailure(result.ErrorMessage ?? "The request failed.");
            }
        }
        catch (Exception ex)
        {
            ShowFailure("Something unexpected went wrong: " + ex.Message);
        }
        finally
        {
            IsBusy = false;
        }
    }

    private void ShowFailure(string message)
    {
        InfoMessage = "";
        ErrorMessage = message;

        // Old data stays on screen only when it is clearly labelled as old.
        if (_retrieved.Count > 0)
        {
            IsShowingPreviousData = true;
            PreviousDataNotice =
                $"Showing previously loaded data from {_lastLoadedLocal:HH:mm:ss}. The latest refresh did not succeed.";
        }
    }

    private bool CanExport() => !IsBusy && !IsExporting;

    [RelayCommand(CanExecute = nameof(CanExport))]
    private async Task ExportAsync()
    {
        IsExporting = true;
        ExportIsError = false;
        ExportMessage = "";

        try
        {
            // Exactly what is on screen under the active filter.
            var toExport = VisibleShipments.ToList();

            if (toExport.Count == 0)
            {
                ExportIsError = true;
                ExportMessage = "There are no shipments to export. Load shipments or choose a different status filter.";
                return;
            }

            var path = await _saveDialog.PickCsvPathAsync($"shipments_{Branch}_{DateTime.Now:yyyyMMdd_HHmm}.csv");
            if (path is null)
            {
                ExportMessage = "Export cancelled. No file was created.";
                return;
            }

            var result = await _exporter.ExportAsync(path, toExport);

            ExportIsError = !result.IsSuccess;
            ExportMessage = result.IsSuccess
                ? $"Exported {toExport.Count} shipment(s) ({SelectedFilter.Label}) to {path}"
                  + (IsShowingPreviousData ? ". Note: these are previously loaded records." : ".")
                : result.Message;
        }
        catch (Exception ex)
        {
            ExportIsError = true;
            ExportMessage = "The export failed unexpectedly: " + ex.Message;
        }
        finally
        {
            IsExporting = false;
        }
    }
}

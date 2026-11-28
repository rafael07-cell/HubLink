using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using HubLink.Application.Configuration;
using HubLink.Application.Interfaces;
using HubLink.Application.Models;
using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;

namespace HubLink.Desktop.ViewModels;

public partial class MainWindowViewModel : ObservableObject
{
    private readonly IShipmentApiClient _client;

    public string Endpoint { get; }
    public string Branch { get; }
    public ObservableCollection<Shipment> Shipments { get; } = new();

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(FetchCommand))]
    private bool isBusy;

    [ObservableProperty]
    private string resultText = "Press Fetch to call the shipment service.";

    [ObservableProperty]
    private bool isError;

    public MainWindowViewModel(HubLinkSettings settings, IShipmentApiClient client)
    {
        _client = client;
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

    private bool CanFetch() => !IsBusy;

    [RelayCommand(CanExecute = nameof(CanFetch))]
    private async Task FetchAsync()
    {
        IsBusy = true;
        IsError = false;
        ResultText = "Loading shipments...";
        try
        {
            var result = await _client.GetShipmentsAsync();

            if (result.IsSuccess)
            {
                Shipments.Clear();
                foreach (var s in result.Shipments)
                    Shipments.Add(s);

                ResultText = result.IsEmpty
                    ? "The service replied successfully but has no shipments for this branch."
                    : $"Loaded {result.Shipments.Count} shipment(s) from the service.";
            }
            else
            {
                IsError = true;
                ResultText = result.ErrorMessage ?? "The request failed.";
            }
        }
        finally
        {
            IsBusy = false;
        }
    }
}

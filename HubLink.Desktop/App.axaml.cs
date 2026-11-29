using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using HubLink.Application.Interfaces;
using HubLink.Desktop.ViewModels;
using HubLink.Desktop.Views;
using HubLink.Desktop.Services;
using HubLink.Infrastructure.Api;
using HubLink.Infrastructure.Export;
using HubLink.Infrastructure.Configuration;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Net.Http;
using System.Threading;

namespace HubLink.Desktop;

public partial class App : Avalonia.Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        var services = new ServiceCollection();

        // Address, branch and timeout come from appsettings.json / environment variables.
        services.AddSingleton(SettingsLoader.Load());

        // One HttpClient for the whole app; the per-request timeout is applied by ShipmentApiClient.
        services.AddSingleton(new HttpClient { Timeout = Timeout.InfiniteTimeSpan });
        services.AddSingleton<IShipmentApiClient, ShipmentApiClient>();
        services.AddSingleton<IShipmentExporter, CsvFileExporter>();
        services.AddSingleton<IFileSaveDialogService, FileSaveDialogService>();

        services.AddSingleton<MainWindowViewModel>();

        Services = services.BuildServiceProvider();

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var viewModel = Services.GetRequiredService<MainWindowViewModel>();
            desktop.MainWindow = new MainWindow { DataContext = viewModel };

            // Load shipments once when the window opens (asynchronous, the window stays responsive).
            viewModel.RefreshCommand.Execute(null);
        }

        base.OnFrameworkInitializationCompleted();
    }
}



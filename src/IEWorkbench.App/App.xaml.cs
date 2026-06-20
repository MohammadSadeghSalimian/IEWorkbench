using System.Windows;
using System.Windows.Threading;
using IEWorkbench.App.ViewModels;
using IEWorkbench.Core.Interfaces;
using IEWorkbench.Infrastructure;
using IEWorkbench.Infrastructure.Handlers;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using ReactiveUI;
using ReactiveUI.Builder;
using System.Reactive.Concurrency;
using System.Diagnostics;

namespace IEWorkbench.App;

public partial class App : Application
{
    private IHost? _host;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        InitializeReactiveUi();

        _host = Host.CreateDefaultBuilder()
            .ConfigureServices(services =>
            {
                services.AddMediator(options =>
                {
                    options.Assemblies = [typeof(MainWindowViewModel), typeof(IEWorkbench.Core.Requests.CheckToolVersionRequest), typeof(CheckToolVersionRequestHandler)];
                    options.ServiceLifetime = ServiceLifetime.Singleton;
                });
                services.AddIEWorkbenchInfrastructure();
                services.AddSingleton<WorkspaceState>();
                services.AddSingleton<VersionPanelViewModel>();
                services.AddSingleton<WorkbenchViewModel>();
                services.AddSingleton<CommandHistoryViewModel>();
                services.AddSingleton<PreviewCacheViewModel>();
                services.AddSingleton<MainWindowViewModel>();
                services.AddSingleton<MainWindow>();
            })
            .Build();

        await _host.StartAsync();

        try
        {
            var userSettingsService = _host.Services.GetRequiredService<IUserSettingsService>();
            var workbench = _host.Services.GetRequiredService<WorkbenchViewModel>();
            workbench.Apply(await userSettingsService.LoadAsync());
        }
        catch (Exception exception)
        {
            Trace.TraceError(exception.ToString());
        }

        var mainWindow = _host.Services.GetRequiredService<MainWindow>();
        mainWindow.Show();
    }

    private static void InitializeReactiveUi()
    {
        var mainThreadScheduler = new SynchronizationContextScheduler(
            new DispatcherSynchronizationContext(Current.Dispatcher));
        RxSchedulers.MainThreadScheduler = mainThreadScheduler;

        RxAppBuilder.CreateReactiveUIBuilder()
            .WithCoreServices()
            .BuildApp();
    }

    protected override async void OnExit(ExitEventArgs e)
    {
        if (_host is not null)
        {
            var workbench = _host.Services.GetService<WorkbenchViewModel>();
            if (workbench is not null)
            {
                try
                {
                    await workbench.SaveSettingsNowAsync();
                }
                catch (Exception exception)
                {
                    Trace.TraceError(exception.ToString());
                }
            }

            await _host.StopAsync();
            _host.Dispose();
        }

        base.OnExit(e);
    }
}

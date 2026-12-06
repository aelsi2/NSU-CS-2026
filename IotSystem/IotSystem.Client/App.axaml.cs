using System;
using System.Threading;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using IotSystem.Client.Model;
using IotSystem.Client.View;
using IotSystem.Client.ViewModel;

namespace IotSystem.Client;

public partial class App : Application
{
    private ICertificateProvider _certificateProvider;

    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
#if DEBUG
        this.AttachDeveloperTools();
#endif
    }

    public App()
    {
        throw new NotSupportedException();
    }

    public App(ICertificateProvider certificateProvider)
    {
        _certificateProvider = certificateProvider;
    }

    public override void OnFrameworkInitializationCompleted()
    {
        SynchronizationContext uiSynchronizationContext =
            new AvaloniaSynchronizationContext(Dispatcher.UIThread, DispatcherPriority.Default);
        MainViewModel viewModel = new MainViewModel(_certificateProvider, uiSynchronizationContext);

        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = viewModel
            };
        }
        else if (ApplicationLifetime is IActivityApplicationLifetime singleViewFactoryApplicationLifetime)
        {
            singleViewFactoryApplicationLifetime.MainViewFactory =
                () => new MainView { DataContext = viewModel };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
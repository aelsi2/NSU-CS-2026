using System.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using IotSystem.Client.Model;

namespace IotSystem.Client.ViewModel;

public partial class MainViewModel : ViewModelBase
{
    private readonly ICertificateProvider _certificateProvider;
    private readonly SynchronizationContext _uiSynchronizationContext;

    [ObservableProperty] public partial object? CurrentPage { get; set; }

    public MainViewModel(ICertificateProvider certificateProvider, SynchronizationContext uiSynchronizationContext)
    {
        _certificateProvider = certificateProvider;
        _uiSynchronizationContext = uiSynchronizationContext;

        GreetingViewModel greeting = new GreetingViewModel();
        greeting.Connect += OnConnect;
        CurrentPage = greeting;
    }

    private void OnConnect(object? sender, GreetingViewModel.ConnectEventArgs e)
    {
        EventLogger logger = new EventLogger();
        ConnectionFactory connectionFactory =
            new ConnectionFactory(e.HostName, e.Port,
                _certificateProvider.ClientCertificate, _certificateProvider.ServerCaCertificate);
        Server server = new Server(logger, connectionFactory);

        MeasurementSource measurementSource = new MeasurementSource();

        ConnectionViewModel pageViewModel =
            new ConnectionViewModel(server, measurementSource, logger, _uiSynchronizationContext);
        CurrentPage = pageViewModel;
    }
}
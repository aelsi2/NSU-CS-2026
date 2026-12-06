using System;
using System.Collections.ObjectModel;
using System.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using IotSystem.Client.Model;
using IotSystem.Client.ViewModel.Events;

namespace IotSystem.Client.ViewModel;

public partial class ConnectionViewModel : ViewModelBase
{
    private readonly SynchronizationContext _uiSyncContext;
    private readonly Server _server;
    private readonly EventLogger _logger;
    private readonly MeasurementSource _source;

    [ObservableProperty] public partial double LastMeasurement { get; private set; }
    [ObservableProperty] public partial TimeSpan MeasurementInterval { get; private set; }
    [ObservableProperty] public partial TimeSpan ReportInterval { get; private set; }

    public ObservableCollection<ILogEvent> LogEvents { get; } = new();

    public ConnectionViewModel(Server server, MeasurementSource source, EventLogger logger,
        SynchronizationContext uiSyncContext)
    {
        _server = server;
        _source = source;
        _logger = logger;
        _uiSyncContext = uiSyncContext;

        MeasurementInterval = _source.MeasurementInterval;
        ReportInterval = _server.ReportInterval;

        _server.MeasurementIntervalChanged += OnServerOnMeasurementIntervalChanged;
        _logger.NewMessage += OnNewMessage;
        _source.Measurement += OnMeasurement;

        _server.Start();
        _source.Start();
    }

    private void OnMeasurement(object? sender, MeasurementEventArgs e)
    {
        _server.SendData(e.Measurement);
        _uiSyncContext.Post(_ =>
        {
            LastMeasurement = e.Measurement.Value;
        }, null);
    }

    private void OnServerOnMeasurementIntervalChanged(object? sender, MeasureIntervalChangedEventArgs e)
    {
        _source.MeasurementInterval = e.MeasurementInterval;
        _uiSyncContext.Post(_ =>
        {
            MeasurementInterval = e.MeasurementInterval;
            ReportInterval = e.ReportInterval;
        }, null);
    }

    private void OnNewMessage(object? sender, LogEventArgs e)
    {
        _uiSyncContext.Post(_ =>
        {
            LogEvents.Add(e.Severity switch
            {
                LogSeverity.Info => new InfoEvent(e.Message),
                LogSeverity.Error => new ErrorEvent(e.Message),
                _ => throw new ArgumentOutOfRangeException()
            });
        }, null);
    }
}
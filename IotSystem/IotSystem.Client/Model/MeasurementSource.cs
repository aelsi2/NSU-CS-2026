using System;
using System.Threading;
using System.Threading.Tasks;
using IotSystem.Model;

namespace IotSystem.Client.Model;

public class MeasurementSource : IAsyncDisposable
{
    private readonly CancellationTokenSource _cancellationTokenSource;
    private readonly Random _random;
    private readonly double _minValue;
    private readonly double _maxValue;
    private readonly object _measurementIntervalLock;
    private readonly object _lifecycleLock;
    private readonly SemaphoreSlim _measurementIntervalSignal;

    private Task? _sourceTask;
    private bool _disposed;

    private TimeSpan _measurementInterval = TimeSpan.FromSeconds(0.25);

    public TimeSpan MeasurementInterval
    {
        get
        {
            lock (_measurementIntervalLock)
            {
                return _measurementInterval;
            }
        }
        set
        {
            lock (_measurementIntervalLock)
            {
                _measurementInterval = value;
                if (_measurementIntervalSignal.CurrentCount == 0)
                {
                    _measurementIntervalSignal.Release();
                }
            }
        }
    }

    public event EventHandler<MeasurementEventArgs>? Measurement;

    public MeasurementSource(double minValue = 0.0, double maxValue = 10.0)
    {
        _cancellationTokenSource = new CancellationTokenSource();
        _random = new Random();
        _minValue = minValue;
        _maxValue = maxValue;
        _lifecycleLock = new object();
        _measurementIntervalLock = new object();
        _measurementIntervalSignal = new SemaphoreSlim(0, 1);
    }

    public void Start()
    {
        lock (_lifecycleLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_sourceTask is not null)
            {
                return;
            }

            _sourceTask = Task.Run(() => RunSource(_cancellationTokenSource.Token));
        }
    }

    private async Task RunSource(CancellationToken cancellationToken = default)
    {
        while (true)
        {
            await _measurementIntervalSignal.WaitAsync(MeasurementInterval, cancellationToken);
            DateTime timeStamp = DateTime.UtcNow;
            double value = _random.NextDouble() * (_maxValue - _minValue) + _minValue;
            Measurement?.Invoke(this, new MeasurementEventArgs(new Measurement(timeStamp, value)));
        }
        // ReSharper disable once FunctionNeverReturns
    }

    public async ValueTask DisposeAsync()
    {
        Task? sourceTask;
        lock (_lifecycleLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            sourceTask = _sourceTask;
        }

        await _cancellationTokenSource.CancelAsync();

        try
        {
            if (sourceTask != null)
            {
                await sourceTask;
            }
        }
        catch
        {
            // expected on shutdown
        }

        _cancellationTokenSource.Dispose();
        _measurementIntervalSignal.Dispose();
    }
}
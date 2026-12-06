using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IotSystem.Model;
using IotSystem.Protocol;
using IotSystem.Protocol.Exceptions;
using IotSystem.Protocol.Handlers;
using IotSystem.Protocol.Packets;

namespace IotSystem.Client.Model;

public class Server : IAsyncDisposable
{
    private static readonly TimeSpan MinInterval = TimeSpan.FromMilliseconds(100);
    private static readonly TimeSpan MaxInterval = TimeSpan.FromSeconds(9);

    private readonly CancellationTokenSource _cancellationTokenSource;
    private readonly SortedSet<Measurement> _measurements;
    private readonly object _lifecycleLock;
    private readonly object _reportIntervalLock;
    private readonly object _reconnectTimeoutLock;
    private readonly SemaphoreSlim _reportIntervalSignal;
    private readonly SemaphoreSlim _dataSignal;
    private readonly SemaphoreSlim _sendLock;

    private readonly ILogger _logger;
    private readonly IConnectionFactory _connectionFactory;

    private Task? _serverTask;
    private bool _disposed;

    private TimeSpan _reportInterval = TimeSpan.FromSeconds(1);
    private TimeSpan _reconnectTimeout = TimeSpan.FromSeconds(5);

    public TimeSpan ReportInterval
    {
        get
        {
            lock (_reportIntervalLock)
            {
                return _reportInterval;
            }
        }
        set
        {
            lock (_reportIntervalLock)
            {
                _reportInterval = value;
                if (_reportIntervalSignal.CurrentCount == 0)
                {
                    _reportIntervalSignal.Release();
                }
            }
        }
    }

    public TimeSpan ReconnectTimeout
    {
        get
        {
            lock (_reconnectTimeoutLock)
            {
                return _reconnectTimeout;
            }
        }
        set
        {
            lock (_reconnectTimeoutLock)
            {
                _reconnectTimeout = value;
            }
        }
    }

    public event EventHandler<MeasureIntervalChangedEventArgs>? MeasurementIntervalChanged;

    public Server(ILogger logger, IConnectionFactory connectionFactory)
    {
        _cancellationTokenSource = new CancellationTokenSource();
        _measurements = new SortedSet<Measurement>();
        _lifecycleLock = new object();
        _reportIntervalLock = new object();
        _reconnectTimeoutLock = new object();
        _reportIntervalSignal = new SemaphoreSlim(0, 1);
        _dataSignal = new SemaphoreSlim(0, 1);
        _sendLock = new SemaphoreSlim(1, 1);

        _logger = logger;
        _connectionFactory = connectionFactory;
    }

    public void Start()
    {
        lock (_lifecycleLock)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);

            if (_serverTask is not null)
            {
                return;
            }

            _serverTask = Task.Run(() => RunServer(_cancellationTokenSource.Token));
        }
    }

    public void SendData(IEnumerable<Measurement> measurements)
    {
        lock (_measurements)
        {
            foreach (var measurement in measurements)
            {
                _measurements.Add(measurement);
            }

            if (_dataSignal.CurrentCount == 0)
            {
                _dataSignal.Release();
            }
        }
    }

    public void SendData(Measurement measurement)
    {
        lock (_measurements)
        {
            _measurements.Add(measurement);

            if (_dataSignal.CurrentCount == 0)
            {
                _dataSignal.Release();
            }
        }
    }

    private async Task RunServer(CancellationToken cancellationToken = default)
    {
        while (true)
        {
            CancellationTokenSource? linkedSource = null;
            Connection? connection = null;
            try
            {
                cancellationToken.ThrowIfCancellationRequested();

                bool hasMeasurements;
                lock (_measurements)
                {
                    hasMeasurements = _measurements.Count != 0;
                }

                if (!hasMeasurements)
                {
                    _logger.LogInfo("Waiting for new data...");
                    // don't actually connect until we have data to send
                    await _dataSignal.WaitAsync(cancellationToken);
                }

                _logger.LogInfo("Connecting...");
                connection = await _connectionFactory.CreateAsync(cancellationToken);
                _logger.LogInfo("Connection established.");

                await connection.SendAsync(new ClientHelloPacket(ProtocolVersion.V1), cancellationToken);
                ServerHelloPacket serverHello = await connection.ReceiveAsync<ServerHelloPacket>(cancellationToken);
                if (serverHello.ProtocolVersion != ProtocolVersion.V1)
                {
                    throw new UnsupportedProtocolException("Unsupported protocol version.");
                }

                _logger.LogInfo("Handshake complete.");

                linkedSource =
                    CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

                Task sendTask = RunSend(connection, linkedSource.Token);
                Task receiveTask = RunReceive(connection, linkedSource.Token);

                // always succeeds, returns the first finished task
                Task firstTask = await Task.WhenAny(sendTask, receiveTask);

                // cancel the other task
                await linkedSource.CancelAsync();

                try
                {
                    // wait for the other task to terminate
                    await Task.WhenAll(sendTask, receiveTask);
                }
                catch
                {
                    // ignore cancellation error or any additional errors
                }

                // propagate the original error upwards (if there is one)
                await firstTask;
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                _logger.LogInfo("Shutting down server.");
                throw;
            }
            catch (ObjectDisposedException)
            {
                throw;
            }
            catch (UnexpectedPacketException exception)
            {
                _logger.LogError(exception.Message);
                await SendError(connection, ErrorCode.UnexpectedPacket, cancellationToken);
            }
            catch (MalformedPacketException exception)
            {
                _logger.LogError(exception.Message);
                await SendError(connection, ErrorCode.MalformedPacket, cancellationToken);
            }
            catch (UnsupportedProtocolException exception)
            {
                _logger.LogError(exception.Message);
                await SendError(connection, ErrorCode.UnsupportedProtocol, cancellationToken);
            }
            catch (PeerErrorException exception)
            {
                _logger.LogError(exception.Message);
            }
            catch (Exception exception)
            {
                _logger.LogError(exception.Message);
                await SendError(connection, ErrorCode.InternalError, cancellationToken);
            }
            finally
            {
                if (connection != null)
                {
                    await connection.DisposeAsync();
                }

                if (linkedSource != null)
                {
                    await linkedSource.CancelAsync();
                    linkedSource.Dispose();
                    // ReSharper disable once RedundantAssignment
                    linkedSource = null;
                    // this is to prevent cancel after dispose
                }
            }

            TimeSpan timeout = ReconnectTimeout;
            _logger.LogInfo($"Reconnecting in {timeout.TotalSeconds} seconds...");
            await Task.Delay(timeout, cancellationToken);
        }
    }

    private async Task RunSend(Connection connection, CancellationToken cancellationToken = default)
    {
        ClientDataPacket.Measurement[] packetMeasurements =
            new ClientDataPacket.Measurement[ClientDataPacket.MaxMeasurements];
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Measurement[]? measurements = null;
            lock (_measurements)
            {
                if (_measurements.Count != 0)
                {
                    measurements = new Measurement[_measurements.Count];
                    _measurements.CopyTo(measurements);
                }
            }

            if (measurements == null)
            {
                _logger.LogInfo("Waiting for new data...");
                await _dataSignal.WaitAsync(cancellationToken);
                continue;
            }

            for (int position = 0; position < measurements.Length;)
            {
                // we have to split the measurements into blocks because there is a limit on message size
                int blockSize = int.Min(ClientDataPacket.MaxMeasurements, measurements.Length - position);

                DateTime startTime = measurements[position].TimeStamp;
                DateTime endTime = measurements[position + blockSize - 1].TimeStamp;

                ClientDataPacket dataPacket = new ClientDataPacket
                {
                    TimeStart = startTime,
                    TimeEnd = endTime,
                };

                for (int i = 0; i < blockSize; i++)
                {
                    Measurement measurement = measurements[position + i];
                    ClientDataPacket.Measurement packetMeasurement = default;
                    packetMeasurement.Value = (Half)measurement.Value;
                    packetMeasurement.SetTime(measurement.TimeStamp, startTime);
                    packetMeasurements[i] = packetMeasurement;
                }

                position += blockSize;

                await _sendLock.WaitAsync(cancellationToken);
                try
                {
                    await connection.SendAsync(dataPacket, packetMeasurements.AsSpan()[..blockSize], cancellationToken);
                }
                finally
                {
                    _sendLock.Release();
                }

                DateTime t0 = startTime.ToLocalTime();
                DateTime t1 = endTime.ToLocalTime();
                _logger.LogInfo($"Data sent\tt0={t0:s} t1={t1:s}");
            }

            TimeSpan reportInterval;
            lock (_reportIntervalLock)
            {
                if (_reportIntervalSignal.CurrentCount == 1)
                {
                    // not async because we're holding the mutex and we 100% know that count is 1
                    _reportIntervalSignal.Wait(cancellationToken);
                }

                reportInterval = _reportInterval;
            }

            await _reportIntervalSignal.WaitAsync(reportInterval, cancellationToken);
        }
    }

    private async Task RunReceive(Connection connection, CancellationToken cancellationToken = default)
    {
        while (true)
        {
            SetDataIntervalPacket? intervalPacket = null;
            bool received = await connection.ReceiveAsync(new CompositeHandler
            {
                [PacketId.Error] = new PacketHandler<ErrorPacket, byte>((_, in error, _) =>
                {
                    throw new PeerErrorException(error.Code);
                }),
                [PacketId.ClientDataAck] = new PacketHandler<ClientDataAckPacket, byte>((_, in serverAck, _) =>
                {
                    Measurement lower = new Measurement(serverAck.TimeStart, double.NegativeInfinity);
                    Measurement upper = new Measurement(serverAck.TimeEnd, double.PositiveInfinity);
                    lock (_measurements)
                    {
                        _measurements.GetViewBetween(lower, upper).Clear();
                    }

                    DateTime t0 = serverAck.TimeStart.ToLocalTime();
                    DateTime t1 = serverAck.TimeEnd.ToLocalTime();
                    _logger.LogInfo($"Data acked\tt0={t0:s} t1={t1:s}");
                }),
                [PacketId.SetDataInterval] = new PacketHandler<SetDataIntervalPacket, byte>((_, in setInterval, _) =>
                {
                    intervalPacket = setInterval;
                    _logger.LogInfo("Measurement interval change requested by server.");
                })
            }, cancellationToken);

            if (!received)
            {
                _logger.LogInfo("Server disconnected.");
                break;
            }

            if (intervalPacket is { } packet)
            {
                bool measurementValid = packet.MeasurementInterval >= MinInterval &&
                                        packet.MeasurementInterval <= MaxInterval;
                bool reportValid = packet.ReportInterval >= MinInterval &&
                                   packet.MeasurementInterval <= MaxInterval;

                if (!reportValid || !measurementValid)
                {
                    await SendError(connection, ErrorCode.BadInterval, cancellationToken);
                    _logger.LogError("Received invalid intervals from server.");
                    continue;
                }

                ReportInterval = packet.ReportInterval;
                MeasurementIntervalChanged?.Invoke(this, new MeasureIntervalChangedEventArgs(
                    packet.MeasurementInterval, packet.ReportInterval));

                // echo the interval packet to acknowledge
                await _sendLock.WaitAsync(cancellationToken);
                try
                {
                    await connection.SendAsync(packet, cancellationToken);
                }
                finally
                {
                    _sendLock.Release();
                }

                _logger.LogInfo("Echoed interval change.");
            }
        }
    }

    private async Task SendError(Connection? connection, ErrorCode errorCode,
        CancellationToken cancellationToken = default)
    {
        if (connection == null)
        {
            return;
        }

        await _sendLock.WaitAsync(cancellationToken);
        try
        {
            await connection.SendAsync(new ErrorPacket(errorCode), cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex.Message);
        }
        finally
        {
            _sendLock.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        Task? serverTask;
        lock (_lifecycleLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            serverTask = _serverTask;
        }

        await _cancellationTokenSource.CancelAsync();

        try
        {
            if (serverTask != null)
            {
                await serverTask;
            }
        }
        catch
        {
            // expected on shutdown
        }

        _cancellationTokenSource.Dispose();
        _reportIntervalSignal.Dispose();
        _dataSignal.Dispose();
        _sendLock.Dispose();
    }
}
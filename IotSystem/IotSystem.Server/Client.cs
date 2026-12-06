using IotSystem.Protocol;
using IotSystem.Protocol.Exceptions;
using IotSystem.Protocol.Handlers;
using IotSystem.Protocol.Packets;

namespace IotSystem.WebServer;

public class Client : IAsyncDisposable
{
    private static readonly TimeSpan IdleTimeout = TimeSpan.FromSeconds(10);

    private readonly IConnection _connection;
    private readonly IPacketHandler _dataHandler;
    private readonly Random _random;

    private ClientDataAckPacket? _lastAck;
    private SetDataIntervalPacket? _lastInterval;

    public Client(IConnection connection)
    {
        _connection = connection;
        _dataHandler = new CompositeHandler
        {
            [PacketId.ClientData] = new PacketHandler<ClientDataPacket, ClientDataPacket.Measurement>(OnClientData),
            [PacketId.SetDataInterval] = new PacketHandler<SetDataIntervalPacket, byte>(OnEchoInterval),
            [PacketId.Error] = new PacketHandler<ErrorPacket, byte>(OnClientError)
        };
        _random = new Random();
        _lastAck = null;
    }

    public async Task Handle(CancellationToken cancellationToken = default)
    {
        try
        {
            ClientHelloPacket hello = await _connection.ReceiveAsync<ClientHelloPacket>(cancellationToken);

            if (hello.ProtocolVersion != ProtocolVersion.V1)
            {
                await _connection.SendAsync(new ErrorPacket(ErrorCode.UnsupportedProtocol), cancellationToken);
                return;
            }

            await _connection.SendAsync(new ServerHelloPacket(ProtocolVersion.V1), cancellationToken);
            
            while (true)
            {
                if (!await _connection.ReceiveAsync(_dataHandler, cancellationToken, IdleTimeout))
                {
                    break;
                }
                if (_lastInterval == null && _random.NextDouble() > 0.9)
                {
                    _lastInterval = new SetDataIntervalPacket
                    {
                        MeasurementInterval = TimeSpan.FromSeconds(_random.NextDouble()),
                        ReportInterval = TimeSpan.FromSeconds(0.5) + TimeSpan.FromSeconds(_random.NextDouble())
                    };
                }
                if (_lastInterval is {} lastInterval)
                {
                    await _connection.SendAsync(lastInterval, cancellationToken);
                }
                if (_lastAck is { } lastAck)
                {
                    await _connection.SendAsync(lastAck, cancellationToken);
                    _lastAck = null;
                }
            }
        }
        catch (MalformedPacketException)
        {
            await _connection.SendAsync(new ErrorPacket(ErrorCode.MalformedPacket), cancellationToken);
        }
        catch (UnexpectedPacketException)
        {
            await _connection.SendAsync(new ErrorPacket(ErrorCode.UnexpectedPacket), cancellationToken);
        }
    }

    private void OnClientData(IConnection connection, in ClientDataPacket packet,
        ReadOnlySpan<ClientDataPacket.Measurement> measurements)
    {
        foreach (var measurement in measurements)
        {
            DateTime time = measurement.GetTime(packet.TimeStart);
            double value = (double)measurement.Value;
            Console.Error.WriteLine($"[{connection.Name}] Client measurement: {time:O} = {value}");
        }
        _lastAck = ClientDataAckPacket.ForData(packet);
    }

    private void OnEchoInterval(IConnection connection, in SetDataIntervalPacket packet, ReadOnlySpan<byte> tail)
    {
        if (_lastInterval is { } lastInterval && lastInterval == packet)
        {
            _lastInterval = null;
        }
    }

    private void OnClientError(IConnection connection, in ErrorPacket packet, ReadOnlySpan<byte> tail)
    {
        if (packet.Code == ErrorCode.BadInterval)
        {
            _lastInterval = null;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();
    }
}
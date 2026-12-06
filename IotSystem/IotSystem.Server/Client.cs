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

    private ClientDataAckPacket? _lastAck;

    public Client(IConnection connection)
    {
        _connection = connection;
        _dataHandler = new PacketHandler<ClientDataPacket, ClientDataPacket.Measurement>(OnClientData);
        _lastAck = null;
    }

    public async Task Handle(CancellationToken cancellationToken = default)
    {
        try
        {
            ClientHelloPacket hello = await _connection.Receive<ClientHelloPacket>(cancellationToken);

            if (hello.ProtocolVersion != ProtocolVersion.V1)
            {
                await _connection.Send(new ErrorPacket(ErrorCode.UnsupportedProtocol), cancellationToken);
                return;
            }

            await _connection.Send(new ServerHelloPacket(ProtocolVersion.V1), cancellationToken);

            while (true)
            {
                if (!await _connection.Receive(_dataHandler, cancellationToken, IdleTimeout))
                {
                    break;
                }
                if (_lastAck is { } lastAck)
                {
                    await _connection.Send(lastAck, cancellationToken);
                    _lastAck = null;
                }
            }
        }
        catch (MalformedPacketException)
        {
            await _connection.Send(new ErrorPacket(ErrorCode.MalformedPacket), cancellationToken);
        }
        catch (UnexpectedPacketException)
        {
            await _connection.Send(new ErrorPacket(ErrorCode.UnexpectedPacket), cancellationToken);
        }
    }

    private void OnClientData(IConnection connection, in ClientDataPacket packet,
        ReadOnlySpan<ClientDataPacket.Measurement> measurements)
    {
        foreach (var measurement in measurements)
        {
            DateTime time = measurement.GetTime(packet.TimeStart);
            double value = (double)measurement.Value;
            Console.Error.WriteLine($"Client measurement: {time:O} = {value}");
        }
        _lastAck = ClientDataAckPacket.ForData(packet);
    }

    public async ValueTask DisposeAsync()
    {
        await _connection.DisposeAsync();
    }
}
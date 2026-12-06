using IotSystem.Protocol.Exceptions;

namespace IotSystem.Protocol.Handlers;

public class CompositeHandler : PacketHandlerImpl
{
    private readonly IPacketHandler?[] _handlers = new IPacketHandler?[256];

    public IPacketHandler? this[PacketId id]
    {
        get => _handlers[(byte)id];
        set => _handlers[(byte)id] = value;
    }

    protected override void HandlePacket(IConnection connection, ReadOnlySpan<byte> packetBytes, 
        PacketId packetId, ReadOnlySpan<byte> payload)
    {
        IPacketHandler? handler = this[packetId];
        if (handler == null)
        {
            throw new UnexpectedPacketException($"Unexpected packet: {packetId}.");
        }

        handler.HandlePacket(connection, packetBytes);
    }
}
namespace WebServer.Protocol.Handlers;

public interface IPacketHandler
{
    public void HandlePacket(IConnection connection, ReadOnlySpan<byte> packetBytes);
}
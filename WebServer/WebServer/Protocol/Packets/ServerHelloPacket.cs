using System.Runtime.InteropServices;

namespace WebServer.Protocol.Packets;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ServerHelloPacket : IPacket
{
    public static PacketId Id => PacketId.ServerHello;
    
    public ProtocolVersion ProtocolVersion;

    public ServerHelloPacket(ProtocolVersion protocolVersion)
    {
        ProtocolVersion = protocolVersion;
    }
}
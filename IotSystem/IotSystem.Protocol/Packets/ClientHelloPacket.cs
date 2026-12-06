using System.Runtime.InteropServices;

namespace IotSystem.Protocol.Packets;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ClientHelloPacket : IPacket
{
    public static PacketId Id => PacketId.ClientHello;

    public ProtocolVersion ProtocolVersion;
    
    public ClientHelloPacket(ProtocolVersion protocolVersion)
    {
        ProtocolVersion = protocolVersion;
    }
}
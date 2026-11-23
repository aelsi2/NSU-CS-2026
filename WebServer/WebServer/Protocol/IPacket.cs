using System.Runtime.InteropServices;

namespace WebServer.Protocol;

public interface IPacket
{
    static abstract PacketId Id { get; }
}
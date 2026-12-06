using System.Runtime.InteropServices;

namespace IotSystem.Protocol;

public interface IPacket
{
    static abstract PacketId Id { get; }
}
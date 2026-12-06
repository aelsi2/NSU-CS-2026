using System.Runtime.InteropServices;

namespace IotSystem.Protocol.Packets;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ErrorPacket : IPacket
{
    public static PacketId Id => PacketId.Error;

    public ErrorCode Code;

    public ErrorPacket(ErrorCode code)
    {
        Code = code;
    }
}
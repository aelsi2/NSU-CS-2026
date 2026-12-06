using System.Runtime.InteropServices;

namespace IotSystem.Protocol;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct CommonHeader
{
    public PacketId PacketId;
    public ushort PayloadSize;
}
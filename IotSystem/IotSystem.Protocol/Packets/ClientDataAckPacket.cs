using System.Runtime.InteropServices;

namespace IotSystem.Protocol.Packets;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ClientDataAckPacket : IPacket
{
    public static PacketId Id => PacketId.ClientDataAck;
    
    private long _timeStartUnix;
    private long _timeEndUnix;

    public DateTime TimeStart
    {
        readonly get => DateTimeOffset.FromUnixTimeSeconds(_timeStartUnix).UtcDateTime;
        set => _timeStartUnix = new DateTimeOffset(value).ToUnixTimeSeconds();
    }
    
    public DateTime TimeEnd
    {
        readonly get => DateTimeOffset.FromUnixTimeSeconds(_timeEndUnix).UtcDateTime;
        set => _timeEndUnix = new DateTimeOffset(value).ToUnixTimeSeconds();
    }

    public static ClientDataAckPacket ForData(ClientDataPacket dataPacket)
    {
        return new ClientDataAckPacket
        {
            TimeStart = dataPacket.TimeStart,
            TimeEnd = dataPacket.TimeEnd,
        };
    }
}
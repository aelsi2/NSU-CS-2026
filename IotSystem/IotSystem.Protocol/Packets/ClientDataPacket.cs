using System.Runtime.InteropServices;

namespace IotSystem.Protocol.Packets;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct ClientDataPacket : IPacket
{
    public const int MaxMeasurements = 128;
        
    public static PacketId Id => PacketId.ClientData;

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    public struct Measurement
    {
        private ushort _timeOffsetDeci;
        private Half _value;

        public Half Value
        {
            readonly get => _value;
            set => _value = value;
        }

        public readonly DateTime GetTime(DateTime baseTime)
        {
            return baseTime +
                   TimeSpan.FromMilliseconds(100 * _timeOffsetDeci);
        }
        
        public void SetTime(DateTime time, DateTime baseTime)
        {
            _timeOffsetDeci = (ushort)((time - baseTime).TotalMilliseconds / 100);
        }
    }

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
}
using System.Runtime.InteropServices;

namespace IotSystem.Protocol.Packets;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
public record struct SetDataIntervalPacket : IPacket
{
    public static PacketId Id => PacketId.SetDataInterval;

    private int _measurementIntervalMillis;
    private int _reportIntervalMillis;

    public TimeSpan MeasurementInterval
    {
        get => TimeSpan.FromMilliseconds(_measurementIntervalMillis);
        set => _measurementIntervalMillis = (int)value.TotalMilliseconds;
    }
    
    public TimeSpan ReportInterval
    {
        get => TimeSpan.FromMilliseconds(_reportIntervalMillis);
        set => _reportIntervalMillis = (int)value.TotalMilliseconds;
    }
}
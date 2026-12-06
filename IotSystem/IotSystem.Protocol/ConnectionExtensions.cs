using IotSystem.Protocol.Exceptions;
using IotSystem.Protocol.Handlers;

namespace IotSystem.Protocol;

public static class ConnectionExtensions
{
    public static Task Send<TPacket>(this IConnection connection, TPacket packet,
        CancellationToken cancellationToken = default) where TPacket : struct, IPacket
    {
        return connection.Send(packet, ReadOnlySpan<byte>.Empty, cancellationToken);
    }

    public static async Task<TPacket> Receive<TPacket>(this IConnection connection,
        CancellationToken cancellationToken = default,
        TimeSpan? timeout = null)
        where TPacket : struct, IPacket
    {
        TPacket packet = default;
        bool gotPacket = await connection.Receive(
            new PacketHandler<TPacket, byte>((_, in p, _) => packet = p), cancellationToken, timeout);
        if (!gotPacket)
        {
            throw new UnexpectedPacketException($"Expected {TPacket.Id}");
        }
        return packet;
    }
}
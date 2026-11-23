using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.VisualBasic.FileIO;
using WebServer.Protocol.Exceptions;

namespace WebServer.Protocol.Handlers;

public delegate void PacketHandlerCallback<TPacket, TTail>(IConnection connection, in TPacket packet,
    ReadOnlySpan<TTail> tail);

public class PacketHandler<TPacket, TTail> : PacketHandlerImpl where TPacket : struct, IPacket where TTail : struct
{
    private readonly PacketHandlerCallback<TPacket, TTail> _callback;

    public PacketHandler(PacketHandlerCallback<TPacket, TTail> callback)
    {
        _callback = callback;
    }

    protected override void HandlePacket(IConnection connection, ReadOnlySpan<byte> packetBytes,
        PacketId packetId, ReadOnlySpan<byte> payload)
    {
        int packetSize = Unsafe.SizeOf<TPacket>();
        if (packetId != TPacket.Id)
        {
            throw new UnexpectedPacketException($"Unexpected packet ID. Expected: {TPacket.Id}, actual: {packetId}.");
        }

        if (payload.Length < packetSize)
        {
            throw new MalformedLineException(
                $"Unexpected payload size ({TPacket.Id}). Expected: {packetSize}, actual: {payload.Length}.");
        }

        ref readonly TPacket packet = ref MemoryMarshal.AsRef<TPacket>(payload);
        ReadOnlySpan<TTail> tail = MemoryMarshal.Cast<byte, TTail>(payload[packetSize..]);
        _callback(connection, in packet, tail);
    }
}
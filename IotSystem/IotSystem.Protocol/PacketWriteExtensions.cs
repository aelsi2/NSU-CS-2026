using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace IotSystem.Protocol;

public static class PacketWriteExtensions
{
    public static void Write<TPacket, TTail>(this TPacket packet, Span<byte> destination, ReadOnlySpan<TTail> tail)
        where TPacket : struct, IPacket where TTail : struct
    {
        int idSize = Unsafe.SizeOf<PacketId>();
        int payloadLenghtSize = Unsafe.SizeOf<ushort>();
        int packetSize = Unsafe.SizeOf<TPacket>();

        ReadOnlySpan<byte> tailBytes = MemoryMarshal.Cast<TTail, byte>(tail);
        int payloadSize = packetSize + tailBytes.Length;
        int totalSize = idSize + payloadLenghtSize + payloadSize;

        if (payloadSize > ushort.MaxValue)
        {
            throw new ArgumentException("Packet too large.");
        }

        if (totalSize > destination.Length)
        {
            throw new ArgumentException("Packet too large.");
        }

        int pos = 0;
        MemoryMarshal.Write(destination[pos..], TPacket.Id);
        pos += Unsafe.SizeOf<PacketId>();
        MemoryMarshal.Write(destination[pos..], (ushort)payloadSize);
        pos += Unsafe.SizeOf<ushort>();
        MemoryMarshal.Write(destination[pos..], packet);
        pos += Unsafe.SizeOf<TPacket>();
        tailBytes.CopyTo(destination[pos..]);
    }

    public static void Write<TPacket>(this TPacket packet, Span<byte> destination) where TPacket : struct, IPacket
    {
        packet.Write(destination, ReadOnlySpan<byte>.Empty);
    }

    public static int GetBufferSize<TPacket, TTail>(this TPacket packet, ReadOnlySpan<TTail> tail)
        where TPacket : struct, IPacket where TTail : struct
    {
        int idSize = Unsafe.SizeOf<PacketId>();
        int payloadLenghtSize = Unsafe.SizeOf<ushort>();
        int packetSize = Unsafe.SizeOf<TPacket>();

        ReadOnlySpan<byte> tailBytes = MemoryMarshal.Cast<TTail, byte>(tail);
        int payloadSize = packetSize + tailBytes.Length;
        return idSize + payloadLenghtSize + payloadSize;
    }
    
    public static int GetBufferSize<TPacket>(this TPacket packet) where TPacket : struct, IPacket
    {
        return packet.GetBufferSize(ReadOnlySpan<byte>.Empty);
    }
}
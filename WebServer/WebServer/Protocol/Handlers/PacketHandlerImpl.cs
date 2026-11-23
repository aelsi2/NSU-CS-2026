using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Microsoft.VisualBasic.FileIO;
using WebServer.Protocol.Exceptions;

namespace WebServer.Protocol.Handlers;

public class PacketHandlerImpl : IPacketHandler
{
    public void HandlePacket(IConnection connection, ReadOnlySpan<byte> packetBytes)
    {
        int headerSize = Unsafe.SizeOf<CommonHeader>();
        
        if (packetBytes.Length < headerSize)
        {
            throw new MalformedLineException("Missing common header.");
        }

        CommonHeader header = MemoryMarshal.Read<CommonHeader>(packetBytes);
        int actualSize = packetBytes.Length - headerSize;

        if (actualSize < header.PayloadSize)
        {
            throw new MalformedLineException(
                $"Payload size less than reported ({header.PacketId}). Reported: {header.PayloadSize}, actual: {actualSize}.");
        }

        ReadOnlySpan<byte> payload = packetBytes[headerSize..][..header.PayloadSize];
        HandlePacket(connection, packetBytes, header.PacketId, payload);
    }

    protected virtual void HandlePacket(IConnection connection, ReadOnlySpan<byte> packetBytes,
        PacketId packetId, ReadOnlySpan<byte> payload)
    {
    }
}
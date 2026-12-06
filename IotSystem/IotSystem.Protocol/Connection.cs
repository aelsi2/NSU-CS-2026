using System.Net.Security;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using IotSystem.Protocol.Exceptions;
using IotSystem.Protocol.Handlers;

namespace IotSystem.Protocol;

public class Connection : IConnection
{
    private const int SendBufferSize = 4096;
    private const int ReceiveBufferSize = 4096;

    private readonly string _name;
    private readonly string _serial;
    private readonly SslStream _stream;
    private readonly byte[] _sendBuffer = new byte[SendBufferSize];
    private readonly byte[] _receiveBuffer = new byte[ReceiveBufferSize];

    private bool _disposed;

    public string Name => _name;
    public string UniqueId => _serial;

    public Connection(SslStream stream)
    {
        X509Certificate2? cert = stream.RemoteCertificate as X509Certificate2;
        _name = cert?.GetNameInfo(X509NameType.SimpleName, forIssuer: false) ??
                throw new ArgumentException("Client is not authenticated.");
        _serial = cert?.SerialNumber ??
                  throw new ArgumentException("Client is not authenticated.");
        _stream = stream;
        _disposed = false;
    }

    public Task SendAsync<TPacket, TTail>(TPacket packet, ReadOnlySpan<TTail> tail, CancellationToken cancellationToken)
        where TPacket : struct, IPacket where TTail : struct
    {
        int packetSize = packet.GetBufferSize(tail);
        if (packetSize > _sendBuffer.Length)
        {
            throw new ArgumentException("Outbound packet is too large.");
        }

        Memory<byte> data = _sendBuffer.AsMemory()[..packetSize];
        packet.Write(data.Span, tail);

        return _stream.WriteAsync(data, cancellationToken).AsTask()
            .ContinueWith(async _ => await _stream.FlushAsync(cancellationToken), cancellationToken);
    }

    public async Task<bool> ReceiveAsync(IPacketHandler handler, CancellationToken cancellationToken = default,
        TimeSpan? timeout = null)
    {
        int commonHeaderSize = Unsafe.SizeOf<CommonHeader>();

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        if (timeout is not null)
        {
            timeoutCts.CancelAfter(timeout.Value);
        }

        try
        {
            await _stream.ReadExactlyAsync(_receiveBuffer.AsMemory()[..commonHeaderSize], timeoutCts.Token);
        }
        catch (OperationCanceledException)
        {
            if (cancellationToken.IsCancellationRequested)
            {
                throw;
            }

            return false;
        }
        catch (EndOfStreamException)
        {
            return false;
        }

        CommonHeader commonHeader = MemoryMarshal.Read<CommonHeader>(_receiveBuffer);
        if (commonHeader.PayloadSize > ReceiveBufferSize + commonHeaderSize)
        {
            throw new MalformedPacketException("Inbound packet is too large");
        }

        try
        {
            await _stream.ReadExactlyAsync(
                _receiveBuffer.AsMemory()[commonHeaderSize..][..commonHeader.PayloadSize], cancellationToken);
        }
        catch (EndOfStreamException)
        {
            throw new MalformedPacketException("Inbound packet is incomplete.");
        }

        handler.HandlePacket(this, _receiveBuffer.AsSpan()[..(commonHeaderSize + commonHeader.PayloadSize)]);
        return true;
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        try
        {
            await _stream.ShutdownAsync();
            await _stream.DisposeAsync();
        }
        catch
        {
            // Ignore errors in dispose
        }
    }
}
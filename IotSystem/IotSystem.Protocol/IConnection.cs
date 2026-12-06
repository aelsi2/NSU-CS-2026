using IotSystem.Protocol.Handlers;

namespace IotSystem.Protocol;

public interface IConnection : IAsyncDisposable
{
    public string Name { get; }

    public Task Send<TPacket, TTail>(TPacket packet, ReadOnlySpan<TTail> tail,
        CancellationToken cancellationToken = default) where TPacket : struct, IPacket where TTail : struct;

    public Task<bool> Receive(IPacketHandler handler, CancellationToken cancellationToken = default,
        TimeSpan? timeout = null);
}
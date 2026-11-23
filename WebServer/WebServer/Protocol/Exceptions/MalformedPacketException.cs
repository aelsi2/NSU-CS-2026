namespace WebServer.Protocol.Exceptions;

public class MalformedPacketException : ProtocolException
{
    public MalformedPacketException(string? message) : base(message)
    {
    }

    public MalformedPacketException(string? message, Exception inner) : base(message, inner)
    {
    }
}
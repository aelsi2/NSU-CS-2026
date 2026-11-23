namespace WebServer.Protocol.Exceptions;

public class UnexpectedPacketException : ProtocolException
{
    public UnexpectedPacketException(string? message) : base(message)
    {
    }

    public UnexpectedPacketException(string? message, Exception inner) : base(message, inner)
    {
    }
}

namespace IotSystem.Protocol.Exceptions;

public class UnsupportedProtocolException : ProtocolException
{
    public UnsupportedProtocolException(string? message) : base(message)
    {
    }

    public UnsupportedProtocolException(string? message, Exception inner) : base(message, inner)
    {
    }
}
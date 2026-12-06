namespace IotSystem.Protocol.Exceptions;

public class PeerErrorException : ProtocolException
{
    public PeerErrorException(string? message) : base(message)
    {
    }

    public PeerErrorException(string? message, Exception inner) : base(message, inner)
    {
    }
    
    public PeerErrorException(ErrorCode errorCode) : base(GetMessage(errorCode)) {}

    private static string GetMessage(ErrorCode errorCode)
    {
        string error = errorCode switch
        {
            ErrorCode.InternalError => "Internal error",
            ErrorCode.MalformedPacket => "Malformed packet",
            ErrorCode.UnsupportedProtocol => "Unsupported protocol version",
            ErrorCode.UnexpectedPacket => "Unexpected packet",
            ErrorCode.BadInterval => "Bad interval",
            ErrorCode.DuplicateConnection => "Duplicate connection",
            _ => throw new ArgumentOutOfRangeException(nameof(errorCode), errorCode, null)
        };
        return $"Peer sent error message: {error}";
    }
}
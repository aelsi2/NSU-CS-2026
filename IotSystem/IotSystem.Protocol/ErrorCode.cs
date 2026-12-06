namespace IotSystem.Protocol;

public enum ErrorCode : ushort
{
    InternalError = 0,
    MalformedPacket = 1,
    UnsupportedProtocol = 2,
    UnexpectedPacket = 3,
    BadInterval = 4,
    DuplicateConnection = 5,
}
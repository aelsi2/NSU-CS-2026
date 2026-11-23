namespace WebServer.Protocol;

public enum PacketId : byte
{
    ClientHello = 0,
    ServerHello = 1,
    Error = 2,
    ClientData = 3,
    ClientDataAck = 4,
    SetDataInterval = 5,
}
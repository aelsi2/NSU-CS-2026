namespace IotSystem.Client.Model;

public struct LogEventArgs(string message, LogSeverity severity)
{
    public readonly string Message = message;
    public readonly LogSeverity Severity = severity;
}
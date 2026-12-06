using System;

namespace IotSystem.Client.Model;

public class EventLogger : ILogger
{
    public EventHandler<LogEventArgs>? NewMessage;
    
    public void Log(string message, LogSeverity severity)
    {
        NewMessage?.Invoke(this, new LogEventArgs(message, severity));
    }
}
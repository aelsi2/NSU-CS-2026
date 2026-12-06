namespace IotSystem.Client.Model;

public interface ILogger
{
    public void LogError(string message)
    {
        Log(message, LogSeverity.Error);
    }

    public void LogInfo(string message)
    {
        Log(message, LogSeverity.Info);
    }

    public void Log(string message, LogSeverity severity);
}
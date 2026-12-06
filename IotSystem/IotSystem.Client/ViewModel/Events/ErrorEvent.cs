namespace IotSystem.Client.ViewModel.Events;

public class ErrorEvent : ILogEvent
{
    public string Message { get; }

    public ErrorEvent(string message)
    {
        Message = message;
    }
}
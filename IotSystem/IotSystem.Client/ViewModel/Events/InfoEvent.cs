namespace IotSystem.Client.ViewModel.Events;

public class InfoEvent : ILogEvent
{
    public string Message { get; }

    public InfoEvent(string message)
    {
        Message = message;
    }
}
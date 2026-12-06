namespace IotSystem.Model;

public struct Measurement : IComparable<Measurement>
{
    public readonly DateTime TimeStamp;
    public readonly Double Value;

    public Measurement(DateTime timeStamp, double value)
    {
        TimeStamp = timeStamp;
        Value = value;
    }

    public int CompareTo(Measurement other)
    {
        var timeStampComparison = TimeStamp.CompareTo(other.TimeStamp);
        if (timeStampComparison != 0)
        {
            return timeStampComparison;
        }
        return Value.CompareTo(other.Value);
    }
}
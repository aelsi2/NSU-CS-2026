using IotSystem.Model;

namespace IotSystem.Client.Model;

public class MeasurementEventArgs(Measurement measurement)
{
    public readonly Measurement Measurement = measurement;
}
using System;

namespace IotSystem.Client.Model;

public struct MeasureIntervalChangedEventArgs(TimeSpan measureInterval, TimeSpan reportInterval)
{
    public readonly TimeSpan MeasurementInterval = measureInterval;
    public readonly TimeSpan ReportInterval = reportInterval;
}
using System;

namespace AlarmSharp.Models;

public enum TimerMode
{
    Duration,
    SpecificTime
}

public enum TimerState
{
    Running,
    Paused,
    Completed
}

public class TimerInfo
{
    public string Id { get; set; } = Guid.NewGuid().ToString()[..8];
    public string Description { get; set; } = "";
    public DateTime TargetTime { get; set; }
    public TimeSpan OriginalDuration { get; set; }
    public TimerMode Mode { get; set; }
    public TimerState State { get; set; } = TimerState.Running;
    public bool Loop { get; set; }
    public DateTime? PausedAt { get; set; }
    public TimeSpan? RemainingWhenPaused { get; set; }
}

using System;

namespace AlarmSharp.Models;

public enum TimerType
{
    Countdown,
    Scheduled
}

public class TimerInfo
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Message { get; set; } = "Timer";
    public TimerType Type { get; set; }
    
    // Countdown specific
    public TimeSpan Duration { get; set; }
    public bool IsLooping { get; set; }
    
    // Scheduled specific
    public DateTime ScheduledTime { get; set; }

    // Runtime state
    public DateTime? CurrentEndTime { get; set; } // For countdowns
    
    public bool IsExpired(DateTime now)
    {
        if (Type == TimerType.Scheduled)
        {
            return now >= ScheduledTime;
        }
        else // Countdown
        {
            return CurrentEndTime.HasValue && now >= CurrentEndTime.Value;
        }
    }

    public TimeSpan GetRemainingTime(DateTime now)
    {
        if (Type == TimerType.Scheduled)
        {
            var remaining = ScheduledTime - now;
            return remaining < TimeSpan.Zero ? TimeSpan.Zero : remaining;
        }
        else
        {
            if (!CurrentEndTime.HasValue) return Duration;
            var remaining = CurrentEndTime.Value - now;
            return remaining < TimeSpan.Zero ? TimeSpan.Zero : remaining;
        }
    }
}
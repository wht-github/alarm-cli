using System;
using System.Collections.Generic;
using System.Linq;
using AlarmSharp.Models;

namespace AlarmSharp.Managers;

public class TimerManager
{
    private List<TimerInfo> _timers = new List<TimerInfo>();

    public IReadOnlyList<TimerInfo> Timers => _timers.AsReadOnly();

    public void AddCountdown(string message, TimeSpan duration, bool isLooping)
    {
        var timer = new TimerInfo
        {
            Message = message,
            Type = TimerType.Countdown,
            Duration = duration,
            IsLooping = isLooping,
            CurrentEndTime = DateTime.Now.Add(duration)
        };
        _timers.Add(timer);
    }

    public void AddScheduled(string message, DateTime scheduledTime)
    {
        var timer = new TimerInfo
        {
            Message = message,
            Type = TimerType.Scheduled,
            ScheduledTime = scheduledTime
        };
        _timers.Add(timer);
    }

    public void DeleteTimer(Guid id)
    {
        var timer = _timers.FirstOrDefault(t => t.Id == id);
        if (timer != null)
        {
            _timers.Remove(timer);
        }
    }

    // Returns list of triggered timers to notify UI
    public List<TimerInfo> Update(DateTime now)
    {
        var triggered = new List<TimerInfo>();
        var toRemove = new List<TimerInfo>();

        foreach (var timer in _timers)
        {
            if (timer.IsExpired(now))
            {
                triggered.Add(timer);

                if (timer.Type == TimerType.Countdown)
                {
                    if (timer.IsLooping)
                    {
                        // Reset for next loop
                        timer.CurrentEndTime = now.Add(timer.Duration);
                    }
                    else
                    {
                        toRemove.Add(timer);
                    }
                }
                else if (timer.Type == TimerType.Scheduled)
                {
                    toRemove.Add(timer);
                }
            }
        }

        foreach (var t in toRemove)
        {
            _timers.Remove(t);
        }

        return triggered;
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Spectre.Console;
using Spectre.Console.Rendering;
using AlarmSharp.UI;
using AlarmSharp.Managers;
using AlarmSharp.Models;

namespace AlarmSharp.Core;


public class MainLoop
{
    private readonly ClockDisplay _clockDisplay;
    private readonly TimerManager _timerManager;
    private readonly NotificationManager _notificationManager;
    private enum UserAction { None, Add, Delete, Quit }
    private UserAction _nextAction = UserAction.None;

    public MainLoop()
    {
        _clockDisplay = new ClockDisplay();
        _timerManager = new TimerManager();
        _notificationManager = new NotificationManager();
        
#if DEBUG
        // Add some sample timers for demonstration
        _timerManager.AddCountdown("Tea Timer", TimeSpan.FromSeconds(10), false);
        _timerManager.AddCountdown("Work Loop", TimeSpan.FromSeconds(30), true);
        _timerManager.AddScheduled("Meeting", DateTime.Now.AddMinutes(1));
#endif
    }

    public async Task Run()
    {
        Console.Title = "AlarmSharp - Simple Clock & Timer";
        Console.CursorVisible = false;

        while (_nextAction != UserAction.Quit)
        {
            await RunLiveLoop();

            switch (_nextAction)
            {
                case UserAction.Add:
                    AddTimer();
                    break;
                case UserAction.Delete:
                    DeleteTimer();
                    break;
            }

            if (_nextAction != UserAction.Quit)
            {
                _nextAction = UserAction.None;
            }
        }
    }

    private async Task RunLiveLoop()
    {
        var layout = new Layout("root")
            .SplitRows(
                new Layout("clock"),
                new Layout("timers"),
                new Layout("help").Size(3)
            );

        await AnsiConsole.Live(layout).StartAsync(async ctx =>
        {
            while (_nextAction == UserAction.None)
            {
                var currentTime = DateTime.Now;
                
                // Update timers
                var triggered = _timerManager.Update(currentTime);
                foreach (var timer in triggered)
                {
                    _notificationManager.ShowToast("Timer Expired", timer.Message);
                    // Also play a beep as a fallback/reinforcement
                    Console.Beep(); 
                }

                var clockPanel = _clockDisplay.GetClockPanel(currentTime);
                layout["clock"].Update(clockPanel);

                var timersTable = GetTimersTable(currentTime);
                layout["timers"].Update(new Panel(timersTable).Header("Timers").Expand());

                layout["help"].Update(new Panel(new Markup("[bold]A[/]: Add Timer  [bold]D[/]: Delete Timer  [bold]Q[/]: Quit")).Border(BoxBorder.None));

                ctx.UpdateTarget(layout);

                if (Console.KeyAvailable)
                {
                    var key = Console.ReadKey(true).Key;
                    switch (key)
                    {
                        case ConsoleKey.A: _nextAction = UserAction.Add; break;
                        case ConsoleKey.D: _nextAction = UserAction.Delete; break;
                        case ConsoleKey.Q: _nextAction = UserAction.Quit; break;
                    }
                }

                await Task.Delay(100);
            }
        });
    }

    private void AddTimer()
    {
        Console.Clear();
        AnsiConsole.MarkupLine("[yellow]Add New Timer[/]");
        
        var message = AnsiConsole.Ask<string>("Message:");
        var type = AnsiConsole.Prompt(
            new SelectionPrompt<TimerType>()
                .Title("Select Timer Type")
                .AddChoices(TimerType.Countdown, TimerType.Scheduled));

        if (type == TimerType.Countdown)
        {
            var durationStr = AnsiConsole.Ask<string>("Duration (e.g. 10m, 1h, 00:05:00):");
            var duration = ParseDuration(durationStr);
            if (duration == TimeSpan.Zero)
            {
                AnsiConsole.MarkupLine("[red]Invalid duration.[/]");
                AnsiConsole.Ask<string>("Press Enter to continue...");
                return;
            }
            
            var isLooping = AnsiConsole.Confirm("Looping?");
            _timerManager.AddCountdown(message, duration, isLooping);
        }
        else
        {
            var timeStr = AnsiConsole.Ask<string>("Time (HH:mm):");
            if (TimeSpan.TryParse(timeStr, out var time))
            {
                var now = DateTime.Now;
                var scheduledTime = now.Date.Add(time);
                if (scheduledTime <= now)
                {
                    scheduledTime = scheduledTime.AddDays(1);
                }
                _timerManager.AddScheduled(message, scheduledTime);
            }
            else
            {
                AnsiConsole.MarkupLine("[red]Invalid time format.[/]");
                AnsiConsole.Ask<string>("Press Enter to continue...");
            }
        }
    }

    private void DeleteTimer()
    {
        Console.Clear();
        if (!_timerManager.Timers.Any())
        {
            AnsiConsole.MarkupLine("[yellow]No timers to delete.[/]");
            AnsiConsole.Ask<string>("Press Enter to continue...");
            return;
        }

        var timer = AnsiConsole.Prompt(
            new SelectionPrompt<TimerInfo>()
                .Title("Select Timer to Delete")
                .PageSize(10)
                .UseConverter(t => $"{t.Message} ({t.Type})")
                .AddChoices(_timerManager.Timers));

        _timerManager.DeleteTimer(timer.Id);
    }

    private TimeSpan ParseDuration(string input)
    {
        if (TimeSpan.TryParse(input, out var ts)) return ts;
        if (input.EndsWith("m") && int.TryParse(input.TrimEnd('m'), out int m)) return TimeSpan.FromMinutes(m);
        if (input.EndsWith("s") && int.TryParse(input.TrimEnd('s'), out int s)) return TimeSpan.FromSeconds(s);
        if (input.EndsWith("h") && int.TryParse(input.TrimEnd('h'), out int h)) return TimeSpan.FromHours(h);
        return TimeSpan.Zero;
    }

    private Table GetTimersTable(DateTime now)
    {
        var table = new Table().Expand();
        table.AddColumn("Message");
        table.AddColumn("Type");
        table.AddColumn("Remaining");

        foreach (var timer in _timerManager.Timers)
        {
            var remaining = timer.GetRemainingTime(now);
            var remainingStr = remaining.ToString(@"hh\:mm\:ss");
            var typeStr = timer.Type == TimerType.Countdown 
                ? (timer.IsLooping ? "Countdown (Loop)" : "Countdown") 
                : "Scheduled";

            table.AddRow(timer.Message, typeStr, remainingStr);
        }
        return table;
    }
}

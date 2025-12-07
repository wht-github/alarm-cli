using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Spectre.Console;
using Spectre.Console.Rendering;
using AlarmSharp.Models;

namespace AlarmSharp.Managers;

public class TimerManager
{
    private TimerInfo? _currentTimer = null;
    private readonly object _timerLock = new();
    public static readonly int SectionHeight = 12; // fixed timers viewport height

    public List<TimerInfo> GetSnapshot()
    {
        lock (_timerLock)
        {
            if (_currentTimer == null)
                return new List<TimerInfo>();
            return new List<TimerInfo> { _currentTimer };
        }
    }

    public void CheckTimers(DateTime now)
    {
        TimerInfo? currentTimer;
        lock (_timerLock)
        {
            currentTimer = _currentTimer;
        }

        if (currentTimer == null || currentTimer.State != TimerState.Running)
            return;

        if (now >= currentTimer.TargetTime)
        {
            lock (_timerLock)
            {
                currentTimer.State = TimerState.Completed;
            }

            Console.WriteLine($"Timer '{currentTimer.Description}' has completed!");

            if (OperatingSystem.IsWindows())
            {
                _ = Task.Run(() =>
                {
                    try
                    {
                        Console.Beep(800, 300);
                        Console.Beep(1000, 300);
                        Console.Beep(800, 300);
                    }
                    catch { }
                });
            }

            // Handle looping
            if (currentTimer.Loop)
            {
                lock (_timerLock)
                {
                    if (currentTimer.Mode == TimerMode.Duration)
                    {
                        currentTimer.TargetTime = DateTime.Now.Add(currentTimer.OriginalDuration);
                    }
                    else
                    {
                        currentTimer.TargetTime = currentTimer.TargetTime.AddDays(1);
                    }
                    currentTimer.State = TimerState.Running;
                }
            }
            else
            {
                // Remove completed non-looping timers after 3 seconds
                _ = Task.Run(async () =>
                {
                    await Task.Delay(3000);
                    lock (_timerLock)
                    {
                        if (_currentTimer == currentTimer)
                        {
                            _currentTimer = null;
                        }
                    }
                });
            }
        }
    }

    public async Task AddTimerDialog()
    {
        var previousCursorVisible = Console.CursorVisible;
        Console.CursorVisible = true;

        // Check if timer already exists
        bool hasExistingTimer = false;
        lock (_timerLock)
        {
            hasExistingTimer = _currentTimer != null;
        }

        if (hasExistingTimer)
        {
            var replace = AnsiConsole.Confirm("[yellow]A timer already exists. Replace it?[/]", false);
            if (!replace)
            {
                Console.CursorVisible = previousCursorVisible;
                return;
            }
        }

        var mode = AnsiConsole.Prompt(
            new SelectionPrompt<string>()
                .Title("[green]Timer mode:[/]")
                .AddChoices("After duration", "At specific time"));

        DateTime targetTime;
        string description;
        TimeSpan? originalDuration = null;
        TimerMode timerMode;

        if (mode == "After duration")
        {
            var hours = AnsiConsole.Prompt(
                new TextPrompt<int>("[green]Hours:[/]")
                    .DefaultValue(0)
                    .Validate(h => h >= 0 && h <= 23
                        ? ValidationResult.Success()
                        : ValidationResult.Error("[red]0-23[/]")));

            var minutes = AnsiConsole.Prompt(
                new TextPrompt<int>("[green]Minutes:[/]")
                    .DefaultValue(1)
                    .Validate(m => m >= 0 && m <= 59
                        ? ValidationResult.Success()
                        : ValidationResult.Error("[red]0-59[/]")));

            var seconds = AnsiConsole.Prompt(
                new TextPrompt<int>("[green]Seconds:[/]")
                    .DefaultValue(0)
                    .Validate(s => s >= 0 && s <= 59
                        ? ValidationResult.Success()
                        : ValidationResult.Error("[red]0-59[/]")));

            var totalSeconds = hours * 3600 + minutes * 60 + seconds;
            if (totalSeconds == 0)
            {
                AnsiConsole.MarkupLine("[red]Duration must be > 0![/]");
                await Task.Delay(1500);
                Console.CursorVisible = previousCursorVisible;
                return;
            }

            originalDuration = TimeSpan.FromSeconds(totalSeconds);
            targetTime = DateTime.Now.Add(originalDuration.Value);
            description = $"{hours}h {minutes}m {seconds}s";
            timerMode = TimerMode.Duration;
        }
        else
        {
            var hour = AnsiConsole.Prompt(
                new TextPrompt<int>("[green]Target hour (0-23):[/]")
                    .DefaultValue(DateTime.Now.Hour)
                    .Validate(h => h >= 0 && h <= 23
                        ? ValidationResult.Success()
                        : ValidationResult.Error("[red]0-23[/]")));

            var minute = AnsiConsole.Prompt(
                new TextPrompt<int>("[green]Target minute (0-59):[/]")
                    .DefaultValue(0)
                    .Validate(m => m >= 0 && m <= 59
                        ? ValidationResult.Success()
                        : ValidationResult.Error("[red]0-59[/]")));

            targetTime = DateTime.Today.AddHours(hour).AddMinutes(minute);
            if (targetTime <= DateTime.Now)
            {
                targetTime = targetTime.AddDays(1);
            }

            description = $"{hour:D2}:{minute:D2}";
            timerMode = TimerMode.SpecificTime;
        }

        var loop = AnsiConsole.Confirm("[yellow]Loop?[/]", false);

        var customName = AnsiConsole.Ask<string>("[green]Timer name (optional):[/]", "");
        if (!string.IsNullOrWhiteSpace(customName))
        {
            description = $"{customName} ({description})";
        }

        lock (_timerLock)
        {
            _currentTimer = new TimerInfo
            {
                Description = description,
                TargetTime = targetTime,
                OriginalDuration = originalDuration ?? TimeSpan.Zero,
                Mode = timerMode,
                Loop = loop
            };
        }

        Console.CursorVisible = previousCursorVisible;
    }

    public void RemoveTimerDialog()
    {
        var previousCursorVisible = Console.CursorVisible;
        Console.CursorVisible = true;

        lock (_timerLock)
        {
            if (_currentTimer == null)
            {
                AnsiConsole.MarkupLine("[red]No timer![/]");
                Thread.Sleep(1000);
                Console.CursorVisible = previousCursorVisible;
                return;
            }
        }

        var confirm = AnsiConsole.Confirm($"[red]Remove timer '{_currentTimer.Description}'?[/]", false);
        if (!confirm)
        {
            Console.CursorVisible = previousCursorVisible;
            return;
        }

        lock (_timerLock)
        {
            _currentTimer = null;
        }

        Console.CursorVisible = previousCursorVisible;
    }

    public void TogglePauseTimerDialog()
    {
        var previousCursorVisible = Console.CursorVisible;
        Console.CursorVisible = true;

        lock (_timerLock)
        {
            if (_currentTimer == null)
            {
                AnsiConsole.MarkupLine("[red]No timer![/]");
                Thread.Sleep(1000);
                Console.CursorVisible = previousCursorVisible;
                return;
            }

            if (_currentTimer.State == TimerState.Running)
            {
                _currentTimer.State = TimerState.Paused;
                _currentTimer.PausedAt = DateTime.Now;
                _currentTimer.RemainingWhenPaused = _currentTimer.TargetTime - DateTime.Now;
            }
            else if (_currentTimer.State == TimerState.Paused)
            {
                _currentTimer.State = TimerState.Running;
                if (_currentTimer.RemainingWhenPaused.HasValue)
                {
                    _currentTimer.TargetTime = DateTime.Now.Add(_currentTimer.RemainingWhenPaused.Value);
                }
                _currentTimer.PausedAt = null;
                _currentTimer.RemainingWhenPaused = null;
            }
            else if (_currentTimer.State == TimerState.Completed)
            {
                AnsiConsole.MarkupLine("[red]Cannot pause/resume a completed timer![/]");
                Thread.Sleep(1000);
            }
        }

        Console.CursorVisible = previousCursorVisible;
    }

    public IRenderable BuildTimersViewport(DateTime currentTime)
    {
        TimerInfo? currentTimer;
        lock (_timerLock)
        {
            currentTimer = _currentTimer;
        }

        if (currentTimer == null)
        {
            return new Panel(new Text("No active timer.", new Style(Color.Grey)).Centered())
                .Border(BoxBorder.Rounded)
                .BorderColor(Color.Grey)
                .Expand();
        }

        var grid = new Grid();
        grid.Expand();
        grid.AddColumn(new GridColumn().NoWrap());
        grid.AddColumn(new GridColumn().NoWrap());
        grid.AddColumn(new GridColumn().NoWrap());
        grid.AddColumn(new GridColumn());
        grid.Columns[0].Padding = new Padding(0, 0, 1, 0);
        grid.Columns[1].Padding = new Padding(0, 0, 1, 0);
        grid.Columns[2].Padding = new Padding(0, 0, 1, 0);
        grid.Columns[3].Padding = new Padding(0, 0, 0, 0);

        // Header
        grid.AddRow(
            new Text("ID", new Style(Color.Grey)) { Overflow = Overflow.Ellipsis },
            new Text("State", new Style(Color.Yellow)) { Overflow = Overflow.Ellipsis },
            new Text("Remaining", new Style(Color.Green)) { Overflow = Overflow.Ellipsis, Justification = Justify.Right },
            new Text("Description", new Style(Color.Blue)) { Overflow = Overflow.Ellipsis }
        );

        var row = GetTimerRow(currentTimer, currentTime);
        grid.AddRow(row);

        return new Panel(grid).Border(BoxBorder.Rounded).BorderColor(Color.Grey).Expand();
    }

    private IRenderable[] GetTimerRow(TimerInfo timer, DateTime currentTime)
    {
        TimeSpan remaining;
        
        if (timer.State == TimerState.Paused && timer.RemainingWhenPaused.HasValue)
        {
            remaining = timer.RemainingWhenPaused.Value;
        }
        else if (timer.State == TimerState.Completed)
        {
            remaining = TimeSpan.Zero;
        }
        else
        {
            remaining = timer.TargetTime - currentTime;
            if (remaining.TotalSeconds < 0)
                remaining = TimeSpan.Zero;
        }

        // Normalize to HH:MM:SS to keep width stable
        var totalHours = (int)Math.Floor(remaining.TotalHours);
        if (totalHours < 0) totalHours = 0;
        var remainingStr = $"{totalHours:D2}:{remaining.Minutes:D2}:{remaining.Seconds:D2}";

        Color color = timer.State switch
        {
            TimerState.Paused => Color.Orange1,
            TimerState.Completed => Color.Red,
            _ => remaining.TotalSeconds <= 10 ? Color.Red :
                 remaining.TotalSeconds <= 60 ? Color.Yellow : Color.Green
        };

        var stateIcon = timer.State switch
        {
            TimerState.Paused => "⏸",
            TimerState.Completed => "✓",
            _ => "⏰"
        };

        var loopIcon = timer.Loop ? " 🔁" : "";

        var id = new Text(timer.Id, new Style(Color.Grey)) { Overflow = Overflow.Ellipsis };
        var state = new Text(timer.State switch
        {
            TimerState.Completed => "DONE",
            TimerState.Paused => "PAUSED",
            _ => "ACTIVE"
        }, new Style(timer.State == TimerState.Completed ? Color.Red : timer.State == TimerState.Paused ? Color.Orange1 : Color.Green))
        { Overflow = Overflow.Ellipsis };
        var remainingCell = new Text(remainingStr, new Style(color)) { Overflow = Overflow.Ellipsis, Justification = Justify.Right };
        var desc = new Text($"{stateIcon} {timer.Description}{loopIcon}", new Style(Color.Grey)) { Overflow = Overflow.Ellipsis };

        return new IRenderable[] { id, state, remainingCell, desc };
    }

}

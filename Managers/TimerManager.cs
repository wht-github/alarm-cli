using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Spectre.Console;
using Spectre.Console.Rendering;
using Windows.Data.Xml.Dom;
using Windows.UI.Notifications;
using AlarmRs.Models;

namespace AlarmRs.Managers;

public class TimerManager
{
    private readonly List<TimerInfo> _timers = new();
    private readonly object _timersLock = new();
    public static readonly int SectionHeight = 12; // fixed timers viewport height

    public List<TimerInfo> GetSnapshot()
    {
        lock (_timersLock)
        {
            return new List<TimerInfo>(_timers);
        }
    }

    public void CheckTimers(DateTime now)
    {
        List<TimerInfo> currentTimers;
        lock (_timersLock)
        {
            currentTimers = new List<TimerInfo>(_timers);
        }

        foreach (var timer in currentTimers.Where(t => t.State == TimerState.Running))
        {
            if (now >= timer.TargetTime)
            {
                lock (_timersLock)
                {
                    timer.State = TimerState.Completed;
                }

                ShowWindowsNotification("Timer Finished!", $"Timer '{timer.Description}' has completed!");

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
                if (timer.Loop)
                {
                    lock (_timersLock)
                    {
                        if (timer.Mode == TimerMode.Duration)
                        {
                            timer.TargetTime = DateTime.Now.Add(timer.OriginalDuration);
                        }
                        else
                        {
                            timer.TargetTime = timer.TargetTime.AddDays(1);
                        }
                        timer.State = TimerState.Running;
                    }
                }
                else
                {
                    // Remove completed non-looping timers after 3 seconds
                    var timerToRemove = timer;
                    _ = Task.Run(async () =>
                    {
                        await Task.Delay(3000);
                        lock (_timersLock)
                        {
                            _timers.Remove(timerToRemove);
                        }
                    });
                }
            }
        }
    }

    public async Task AddTimerDialog()
    {
        var previousCursorVisible = Console.CursorVisible;
        Console.CursorVisible = true;
        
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

        lock (_timersLock)
        {
            _timers.Add(new TimerInfo
            {
                Description = description,
                TargetTime = targetTime,
                OriginalDuration = originalDuration ?? TimeSpan.Zero,
                Mode = timerMode,
                Loop = loop
            });
        }
        
        Console.CursorVisible = previousCursorVisible;
    }

    public void RemoveTimerDialog()
    {
        var previousCursorVisible = Console.CursorVisible;
        Console.CursorVisible = true;
        
        lock (_timersLock)
        {
            if (_timers.Count == 0)
            {
                AnsiConsole.MarkupLine("[red]No timers![/]");
                Thread.Sleep(1000);
                Console.CursorVisible = previousCursorVisible;
                return;
            }

            var choices = _timers.Select(t => $"[{t.Id}] {t.Description}").ToList();
            choices.Add("Cancel");

            var choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("[red]Remove which timer?[/]")
                    .AddChoices(choices));

            if (choice == "Cancel")
            {
                Console.CursorVisible = previousCursorVisible;
                return;
            }

            var id = choice.Split(']')[0].TrimStart('[');
            var timer = _timers.FirstOrDefault(t => t.Id == id);
            if (timer != null)
            {
                _timers.Remove(timer);
            }
        }
        
        Console.CursorVisible = previousCursorVisible;
    }

    public void TogglePauseTimerDialog()
    {
        var previousCursorVisible = Console.CursorVisible;
        Console.CursorVisible = true;
        
        lock (_timersLock)
        {
            if (_timers.Count == 0)
            {
                AnsiConsole.MarkupLine("[red]No timers![/]");
                Thread.Sleep(1000);
                Console.CursorVisible = previousCursorVisible;
                return;
            }

            var choices = _timers.Select(t => $"[{t.Id}] {t.Description} ({t.State})").ToList();
            choices.Add("Cancel");

            var choice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("[yellow]Toggle pause for which timer?[/]")
                    .AddChoices(choices));

            if (choice == "Cancel")
            {
                Console.CursorVisible = previousCursorVisible;
                return;
            }

            var id = choice.Split(']')[0].TrimStart('[');
            var timer = _timers.FirstOrDefault(t => t.Id == id);
            if (timer != null)
            {
                if (timer.State == TimerState.Running)
                {
                    timer.State = TimerState.Paused;
                    timer.PausedAt = DateTime.Now;
                    timer.RemainingWhenPaused = timer.TargetTime - DateTime.Now;
                }
                else if (timer.State == TimerState.Paused)
                {
                    timer.State = TimerState.Running;
                    if (timer.RemainingWhenPaused.HasValue)
                    {
                        timer.TargetTime = DateTime.Now.Add(timer.RemainingWhenPaused.Value);
                    }
                    timer.PausedAt = null;
                    timer.RemainingWhenPaused = null;
                }
            }
        }
        
        Console.CursorVisible = previousCursorVisible;
    }

    public IRenderable BuildTimersViewport(DateTime currentTime)
    {
        List<TimerInfo> currentTimers;
        lock (_timersLock)
        {
            currentTimers = new List<TimerInfo>(_timers);
        }

        // Reserve 2 lines for panel borders and 1 line for header inside the grid
        var maxRows = Math.Max(0, SectionHeight - 3);

        if (currentTimers.Count == 0)
        {
            return new Panel(new Text("No active timers.", new Style(Color.Grey)).Centered())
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

        var rowsToShow = currentTimers.Take(maxRows).ToList();
        foreach (var t in rowsToShow)
        {
            var row = GetTimerRow(t, currentTime);
            grid.AddRow(row);
        }

        var remaining = currentTimers.Count - rowsToShow.Count;
        if (remaining > 0)
        {
            grid.AddRow(new Text($"(+{remaining} more)", new Style(Color.Grey)) { Overflow = Overflow.Ellipsis }, new Text(""), new Text(""), new Text(""));
        }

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

    private void ShowWindowsNotification(string title, string message)
    {
        try
        {
            var toastXml = ToastNotificationManager.GetTemplateContent(ToastTemplateType.ToastText02);
            var stringElements = toastXml.GetElementsByTagName("text");
            stringElements[0].AppendChild(toastXml.CreateTextNode(title));
            stringElements[1].AppendChild(toastXml.CreateTextNode(message));
            var toast = new ToastNotification(toastXml);
            var notifier = ToastNotificationManager.CreateToastNotifier("AlarmRs Timer");
            notifier.Show(toast);
        }
        catch { }
    }
}

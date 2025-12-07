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
    private bool _shouldExit = false;
    private bool _forceImmediateRender = false;

    public MainLoop()
    {
        _clockDisplay = new ClockDisplay();
        _timerManager = new TimerManager();
    }

    public async Task Run()
    {
        Console.Title = "AlarmSharp - Simple Clock & Timer";
        Console.CursorVisible = false;

        while (!_shouldExit)
        {
            try
            {
                // Clear console and render current state
                Console.Clear();

                var now = DateTime.Now;

                // Check timers logic
                _timerManager.CheckTimers(now);

                // Render the UI
                RenderUI(now);

                // Check for user input (non-blocking)
                if (Console.KeyAvailable)
                {
                    await HandleInput();
                }

                // If a dialog was just shown, re-render immediately
                if (_forceImmediateRender)
                {
                    _forceImmediateRender = false;
                    continue;
                }

                // Wait before next update (approx 1 second)
                await Task.Delay(1000 - DateTime.Now.Millisecond);
            }
            catch (Exception ex)
            {
                // Simple error handling - just continue
                Console.WriteLine($"Error: {ex.Message}");
                await Task.Delay(1000);
            }
        }

        Console.Clear();
        Console.WriteLine("Goodbye!");
        Console.CursorVisible = true;
    }

    private void RenderUI(DateTime currentTime)
    {
        try
        {
            // Render clock
            var clockPanel = _clockDisplay.GetClockPanel(currentTime);
            AnsiConsole.Write(clockPanel);

            // Render timers
            AnsiConsole.WriteLine();
            var timersRenderable = _timerManager.BuildTimersViewport(currentTime);
            AnsiConsole.Write(timersRenderable);

            // Render help
            AnsiConsole.WriteLine();
            var helpText = new Markup("[grey]Press [green]A[/] Add | [yellow]R[/] Remove | [orange1]P[/] Pause/Resume | [red]Q[/] Quit[/]");
            AnsiConsole.Write(helpText);
        }
        catch
        {
            // If rendering fails, fall back to simple text
            var dateStr = currentTime.ToString("yyyy-MM-dd dddd");
            var timeZoneOffset = currentTime.ToString("zzz");
            Console.WriteLine($"Time: {currentTime:HH:mm:ss}");
            Console.WriteLine($"Date: {dateStr} (UTC{timeZoneOffset})");
            Console.WriteLine("Timers: (Rendering failed)");
            Console.WriteLine("Press A=Add, R=Remove, P=Pause/Resume, Q=Quit");
        }
    }

    private async Task HandleInput()
    {
        var key = Console.ReadKey(true);

        switch (key.Key)
        {
            case ConsoleKey.A:
                Console.CursorVisible = true;
                await _timerManager.AddTimerDialog();
                Console.CursorVisible = false;
                _forceImmediateRender = true;
                break;

            case ConsoleKey.R:
                Console.CursorVisible = true;
                _timerManager.RemoveTimerDialog();
                Console.CursorVisible = false;
                _forceImmediateRender = true;
                break;

            case ConsoleKey.P:
                Console.CursorVisible = true;
                _timerManager.TogglePauseTimerDialog();
                Console.CursorVisible = false;
                _forceImmediateRender = true;
                break;

            case ConsoleKey.Q:
            case ConsoleKey.Escape:
                _shouldExit = true;
                break;
        }

        // Clear any additional buffered keys
        while (Console.KeyAvailable)
        {
            Console.ReadKey(true);
        }
    }
}

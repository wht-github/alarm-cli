using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Spectre.Console;
using Spectre.Console.Rendering;
using AlarmRs.UI;
using AlarmRs.Managers;
using AlarmRs.Models;

namespace AlarmRs.Core;

public class MainLoop
{
    private readonly ClockDisplay _clockDisplay;
    private readonly TimerManager _timerManager;
    private CancellationTokenSource? _renderCts;
    private bool _shouldExit = false;
    private string? _lastFrameSignature;
    private static readonly int HelpSectionHeight = 1;

    public MainLoop()
    {
        _clockDisplay = new ClockDisplay();
        _timerManager = new TimerManager();
    }

    public async Task Run()
    {
        Console.Title = "Spectre.Console Clock & Timers";
        Console.CursorVisible = false;
        
        // Set console buffer to prevent scrolling
        try
        {
            Console.SetBufferSize(Console.WindowWidth, Console.WindowHeight);
        }
        catch { }

        while (!_shouldExit)
        {
            _renderCts = new CancellationTokenSource();
            
            try
            {
                await AnsiConsole.Live(new Text("Initializing..."))
                    .StartAsync(async ctx =>
                    {
                        var inputTask = InputLoop(_renderCts.Token, ctx);
                        var renderTask = RenderLoop(_renderCts.Token, ctx);
                        
                        await Task.WhenAny(renderTask, inputTask);
                    });
            }
            catch { }
            
            if (_shouldExit)
            {
                break;
            }
            
            await Task.Delay(100);
        }
        
        Console.Clear();
        AnsiConsole.MarkupLine("[green]Goodbye![/]");
    }

    private async Task RenderLoop(CancellationToken ct, LiveDisplayContext ctx)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                var now = DateTime.Now;
                
                // Check timers logic
                _timerManager.CheckTimers(now);

                // Build a lightweight signature to avoid redundant full re-renders
                var currentTimers = _timerManager.GetSnapshot();
                string frameSignature;
                {
                    var timerSig = string.Join("|", currentTimers.Select(t =>
                    {
                        TimeSpan rem;
                        if (t.State == TimerState.Paused && t.RemainingWhenPaused.HasValue)
                            rem = t.RemainingWhenPaused.Value;
                        else if (t.State == TimerState.Completed)
                            rem = TimeSpan.Zero;
                        else
                            rem = t.TargetTime - now;
                        if (rem.TotalSeconds < 0) rem = TimeSpan.Zero;
                        var secs = (int)Math.Floor(rem.TotalSeconds);
                        return $"{t.Id}:{secs}:{(int)t.State}:{(t.Loop ? 1 : 0)}";
                    }));
                    frameSignature = $"{now:HH:mm:ss}|{timerSig}";
                }

                if (!string.Equals(_lastFrameSignature, frameSignature, StringComparison.Ordinal))
                {
                    var root = GetMainLayout(now);
                    ctx.UpdateTarget(root);
                    _lastFrameSignature = frameSignature;
                }

                var delay = Math.Max(50, 1000 - DateTime.Now.Millisecond);
                await Task.Delay(delay, ct);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                // Ignore render errors
            }
        }
    }

    private async Task InputLoop(CancellationToken ct, LiveDisplayContext ctx)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(100, ct);
                
                if (!Console.KeyAvailable)
                    continue;

                var key = Console.ReadKey(true);
                
                if (key.Key == ConsoleKey.A)
                {
                    _renderCts?.Cancel();
                    await _timerManager.AddTimerDialog();
                    // Flush any buffered repeat keys to avoid rapid restarts/flicker
                    while (Console.KeyAvailable) Console.ReadKey(true);
                    _renderCts = new CancellationTokenSource();
                    return; // Restart the render loop
                }
                else if (key.Key == ConsoleKey.R)
                {
                    _renderCts?.Cancel();
                    _timerManager.RemoveTimerDialog();
                    while (Console.KeyAvailable) Console.ReadKey(true);
                    _renderCts = new CancellationTokenSource();
                    return;
                }
                else if (key.Key == ConsoleKey.P)
                {
                    _renderCts?.Cancel();
                    _timerManager.TogglePauseTimerDialog();
                    while (Console.KeyAvailable) Console.ReadKey(true);
                    _renderCts = new CancellationTokenSource();
                    return;
                }
                else if (key.Key == ConsoleKey.Q || key.Key == ConsoleKey.Escape)
                {
                    _shouldExit = true;
                    _renderCts?.Cancel();
                    break;
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch
            {
                // Ignore input errors
            }
        }
    }

    private IRenderable GetMainLayout(DateTime currentTime)
    {
        var clockPanel = _clockDisplay.GetClockPanel(currentTime);
        var timersRenderable = _timerManager.BuildTimersViewport(currentTime);

        // Help text
        var helpText = new Markup("[grey]Press [green]A[/] Add | [yellow]R[/] Remove | [orange1]P[/] Pause/Resume | [red]Q[/] Quit[/]");

        var root = new Layout("Root")
            .SplitRows(
                new Layout("Clock").Size(ClockDisplay.Height),
                new Layout("Timers").Size(TimerManager.SectionHeight),
                new Layout("Help").Size(HelpSectionHeight)
            );

        root["Clock"].Update(clockPanel);
        root["Timers"].Update(timersRenderable);
        root["Help"].Update(helpText);

        return root;
    }
}

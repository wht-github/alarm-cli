using System;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace AlarmSharp.UI;

public class ClockDisplay
{
    public static readonly int Height = 10; // approx figlet + borders (date in header)

    public Panel GetClockPanel(DateTime currentTime)
    {
        var timeStr = currentTime.ToString("HH:mm:ss");
        var dateStr = currentTime.ToString("yyyy-MM-dd dddd");
        var timeZoneOffset = currentTime.ToString("zzz");

        var timeFiglet = new FigletText(timeStr)
            .Color(Color.Green);

        return new Panel(timeFiglet)
            .Border(BoxBorder.Rounded)
            .Header($"[yellow]{dateStr} (UTC{timeZoneOffset})[/]")
            .BorderColor(Color.Teal)
            .Expand();
    }
}

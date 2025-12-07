using System;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace AlarmSharp.UI;

public class ClockDisplay
{
    public static readonly int Height = 10; // approx figlet + date + borders

    public Panel GetClockPanel(DateTime currentTime)
    {
        var timeStr = currentTime.ToString("HH:mm:ss");
        var dateStr = currentTime.ToString("yyyy-MM-dd dddd");

        var timeFiglet = new FigletText(timeStr)
            .Color(Color.Green);

        var dateText = new Text(dateStr, new Style(Color.Blue, decoration: Decoration.Bold))
            .Centered();

        var clockContent = new Rows(
            timeFiglet,
            dateText
        );

        return new Panel(clockContent)
            .Border(BoxBorder.Rounded)
            .Header("[yellow]Current Time[/]")
            .BorderColor(Color.Teal)
            .Expand();
    }
}

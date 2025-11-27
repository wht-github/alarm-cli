using Spectre.Console;

namespace AlarmRs;

class Program
{
    static async Task Main(string[] args)
    {
        Console.Title = "Spectre.Console Digital Clock";

        // Create a layout to center the clock vertically and horizontally if needed,
        // but for simplicity, we'll just use a Panel that expands.
        
        await AnsiConsole.Live(GetClockPanel(DateTime.Now))
            .AutoClear(false)
            .Overflow(VerticalOverflow.Ellipsis)
            .Cropping(VerticalOverflowCropping.Top)
            .StartAsync(async ctx =>
            {
                while (true)
                {
                    var now = DateTime.Now;
                    ctx.UpdateTarget(GetClockPanel(now));
                    await Task.Delay(1000);
                }
            });
    }

    static Panel GetClockPanel(DateTime time)
    {
        var timeStr = time.ToString("HH:mm:ss");
        var dateStr = time.ToString("yyyy-MM-dd dddd");

        // Use the default Figlet font
        var timeFiglet = new FigletText(timeStr)
            .Centered()
            .Color(Color.Green);

        var dateText = new Text(dateStr, new Style(Color.Blue, decoration: Decoration.Bold))
            .Centered();

        var content = new Rows(
            timeFiglet,
            new Rule { Style = Style.Parse("grey") },
            dateText
        );

        return new Panel(content)
            .Border(BoxBorder.Rounded)
            .Header("[yellow]Spectre.Console Clock[/]")
            .BorderColor(Color.Teal)
            .Expand();
    }
}

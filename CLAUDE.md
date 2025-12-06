# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project Overview

AlarmSharp (also referenced as AlarmRs in code) is a C# .NET console application that provides a real-time clock display with timer management capabilities. It uses Spectre.Console for rich terminal UI and Windows-specific APIs for notifications.

**Platform**: Windows-only (requires Windows 10.0.17763.0 or later due to `Windows.UI.Notifications` API usage)
**Target Framework**: `.NET 10.0-windows10.0.19041.0`
**Dependencies**: Spectre.Console (v0.54.0), Spectre.Console.Analyzer (v1.0.0)

## Common Development Commands

```bash
# Restore dependencies
dotnet restore

# Build the project
dotnet build

# Run the application
dotnet run

# Clean build artifacts
dotnet clean

# Run with specific configuration
dotnet run --configuration Release

# Build for specific runtime
dotnet build --runtime win-x64
```

**Note**: There are no test projects currently. Consider adding unit tests for core logic.

## Architecture Overview

The application follows a layered architecture with clear separation of concerns:

### Core Components

1. **`Program.cs`** - Entry point
   - Minimal main method that instantiates and runs `MainLoop`

2. **`Core/MainLoop.cs`** - Application orchestration
   - Manages the main render and input loops using Spectre.Console Live display
   - Coordinates between UI components and timer management
   - Key bindings handler: A (Add), R (Remove), P (Pause/Resume), Q/Esc (Quit)
   - Implements frame signature optimization to avoid redundant re-renders

3. **`Managers/TimerManager.cs`** - Timer business logic
   - Thread-safe timer collection management (`lock`-based)
   - Dialog interfaces for adding/removing/pausing timers
   - Timer completion handling with Windows notifications and console beeps
   - Supports looping timers and automatic cleanup of completed timers
   - Builds timer display viewport for UI

4. **`Models/TimerInfo.cs`** - Data models
   - `TimerInfo` class with timer properties and unique ID generation
   - Enums: `TimerMode` (Duration, SpecificTime), `TimerState` (Running, Paused, Completed)

5. **`UI/ClockDisplay.cs`** - Presentation component
   - Renders clock using figlet font for time display
   - Shows current date in formatted panel

### Key Architectural Patterns

- **Live Display Pattern**: Uses `AnsiConsole.Live()` for real-time updates with cancellation tokens
- **Thread-Safe Collections**: `TimerManager` uses `lock` for concurrent access to timer list
- **Optimized Rendering**: Frame signature comparison avoids unnecessary UI updates
- **Dialog Flow**: Interactive dialogs use Spectre.Console prompts with proper cursor visibility management

## Key Bindings Reference

| Key | Action | Notes |
|-----|--------|-------|
| **A** | Add timer | Opens duration/specific time dialog |
| **R** | Remove timer | Select from active timers list |
| **P** | Pause/Resume timer | Toggle pause state for selected timer |
| **Q** or **Esc** | Quit application | Exits gracefully |

## Platform Limitations

- **Windows-only**: Uses `Windows.UI.Notifications` for toast notifications and `Console.Beep()` for audio alerts
- **Console Buffer**: Attempts to set console buffer size; failures are silently caught
- **Spectre.Console**: Requires compatible terminal; may have rendering issues in some environments

## Dependency Management

- Dependencies are managed via NuGet package references in `AlarmSharp.csproj`
- Spectre.Console.Analyzer provides code analysis during build
- To add new packages: `dotnet add package <PackageName>`

## Development Notes

- **Namespace**: The code uses `AlarmRs` namespace (historical name), but project file is `AlarmSharp.csproj`
- **Error Handling**: Most exceptions are caught and ignored to maintain UI stability
- **Performance**: Render loop delays are calculated to sync with second boundaries
- **Timer Completion**: Non-looping timers auto-remove after 3 seconds; looping timers reset automatically

## Adding New Features

1. **New UI Components**: Create in `UI/` folder, follow `ClockDisplay` pattern
2. **New Managers**: Add to `Managers/` folder, implement thread-safe operations
3. **New Models**: Add to `Models/` folder with appropriate serialization considerations
4. **Keyboard Shortcuts**: Modify `MainLoop.InputLoop()` method
5. **Timer Logic**: Extend `TimerManager` with new timer types or behaviors

## Troubleshooting

- **Build fails**: Ensure .NET 10.0 SDK is installed and Windows SDK matches target version
- **Notifications not working**: Verify Windows 10+ and notification settings
- **UI flickering**: May indicate terminal compatibility issues with Spectre.Console
- **Timer accuracy**: Render loop syncs to second boundaries; minor drift possible
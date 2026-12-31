using VcrSharp.Cli.Commands;
using VcrSharp.Core.Parsing.Ast;

namespace VcrSharp.Cli.Helpers;

/// <summary>
/// Builds ICommand lists programmatically from CLI settings.
/// Allows direct capture commands to reuse the recording session without tape files.
/// </summary>
public static class CommandListBuilder
{
    /// <summary>
    /// Builds a command list for a snap (static screenshot after command completes).
    /// </summary>
    public static List<ICommand> BuildSnapCommands(DirectCaptureSettings settings, string outputPath)
    {
        var commands = new List<ICommand>();

        // Add Set commands for configuration
        AddSettingCommands(commands, settings);

        // Add the Exec command to run the shell command
        commands.Add(new ExecCommand(settings.Command));

        // Wait for the command's output to settle before grabbing the frame.
        // Without this the Screenshot fires the instant Exec launches the process —
        // before any output has arrived — and captures an empty grid.
        commands.Add(new WaitCommand());

        // Add Screenshot command to capture final frame as SVG
        commands.Add(new ScreenshotCommand(outputPath));

        return commands;
    }

    /// <summary>
    /// Builds a command list for a capture (animated recording of command output).
    /// </summary>
    public static List<ICommand> BuildCaptureCommands(DirectCaptureSettings settings, string outputPath)
    {
        var commands = new List<ICommand>();

        // Add Set commands for configuration
        AddSettingCommands(commands, settings);

        // Add Output command for animated SVG
        commands.Add(new OutputCommand(outputPath));

        // Add the Exec command to run the shell command
        commands.Add(new ExecCommand(settings.Command));

        return commands;
    }

    private static void AddSettingCommands(List<ICommand> commands, DirectCaptureSettings settings)
    {
        if (!string.IsNullOrWhiteSpace(settings.Theme))
        {
            commands.Add(new SetCommand("Theme", settings.Theme));
        }

        if (settings.Cols.HasValue)
        {
            commands.Add(new SetCommand("Cols", settings.Cols.Value));
        }

        if (settings.Rows.HasValue)
        {
            commands.Add(new SetCommand("Rows", settings.Rows.Value));
        }

        if (settings.FontSize.HasValue)
        {
            commands.Add(new SetCommand("FontSize", settings.FontSize.Value));
        }

        if (settings.DisableCursor)
        {
            commands.Add(new SetCommand("DisableCursor", true));
        }

        if (settings.TransparentBackground)
        {
            commands.Add(new SetCommand("TransparentBackground", true));
        }

        if (!string.IsNullOrWhiteSpace(settings.EndBuffer))
        {
            // Same rules as a tape `Set EndBuffer`: units ms/s/m, a bare number is seconds.
            var endBuffer = VcrSharp.Core.Session.SessionOptions.ToDuration(settings.EndBuffer);
            commands.Add(new SetCommand("EndBuffer", endBuffer));
        }
    }
}

using Spectre.Console;
using Spectre.Console.Cli;
using VcrSharp.Cli.Helpers;
using VcrSharp.Core.Config;
using VcrSharp.Core.Logging;
using VcrSharp.Core.Parsing;
using VcrSharp.Core.Parsing.Ast;
using VcrSharp.Core.Session;
using VcrSharp.Core.Settings;
using VcrSharp.Infrastructure.Processes;
using VcrSharp.Infrastructure.Session;

namespace VcrSharp.Cli.Commands;

/// <summary>
/// Command to record a tape file.
/// </summary>
public class RecordCommand : AsyncCommand<RecordCommand.Settings>
{
    /// <summary>
    /// Settings for the record command.
    /// </summary>
    public class Settings : CommandSettings
    {
        /// <summary>
        /// Gets or sets the tape file path.
        /// </summary>
        [CommandArgument(0, "<tape-file>")]
        public required string TapeFile { get; init; } = string.Empty;

        /// <summary>
        /// Gets or sets whether to enable verbose logging.
        /// </summary>
        [CommandOption("-v|--verbose")]
        public required bool Verbose { get; init; }

        /// <summary>
        /// Gets or sets SET command overrides from command-line.
        /// These override any SET commands in the tape file.
        /// Format: Key=Value (e.g., --set FontSize=24 --set Theme=Dracula)
        /// </summary>
        [CommandOption("--set <KEY=VALUE>")]
        [PairDeconstructor(typeof(SetCommandDeconstructor))]
        public required ILookup<string, string>? SetOverrides { get; init; }

        /// <summary>
        /// Gets or sets additional output files from command-line.
        /// These are appended to any Output commands in the tape file.
        /// </summary>
        [CommandOption("-o|--output <FILE>")]
        public required string[]? OutputFiles { get; init; }
    }


    /// <summary>
    /// Executes the record command asynchronously.
    /// </summary>
    public override async Task<int> ExecuteAsync(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        // Configure logging based on verbose flag
        VcrLogger.Configure(settings.Verbose);

        try
        {
            Logo.WriteLogo();

            // Validate tape file exists
            if (!File.Exists(settings.TapeFile))
            {
                AnsiConsole.MarkupLineInterpolated($"[bold red]Error:[/] Tape file not found: {settings.TapeFile}");
                return 1;
            }

            try
            {
                // Parse tape file
                var parser = new TapeParser();
                var commands = await parser.ParseFileAsync(settings.TapeFile);

                // Surface deprecation guidance for the authored tape (non-fatal).
                foreach (var warning in SettingDeprecations.Collect(commands))
                    AnsiConsole.MarkupLineInterpolated($"[yellow]⚠ {warning}[/]");

                // Expand the config layer: Use presets, Exec macros, Run sugar, derived Output
                // (resolved against a vcr.toml discovered by walking up from the tape's directory).
                commands = PresetResolver.ResolveWithDiscovery(commands, settings.TapeFile);

                // Apply CLI overrides (--set and --output parameters)
                commands = ApplyCliOverrides(commands, settings);

                // Extract session options from Set commands
                var options = SessionOptions.FromCommands(commands);

                // Reject out-of-range or contradictory settings before a shell is launched.
                var settingErrors = options.Validate();
                if (settingErrors.Count > 0)
                {
                    AnsiConsole.MarkupLine("[bold red]Error:[/] Invalid settings:");
                    foreach (var error in settingErrors)
                        AnsiConsole.MarkupLineInterpolated($"  [red]✗[/] {error}");
                    return 1;
                }

                // Collect outputs declared by the tape (and any appended via --output).
                var outputs = commands.OfType<OutputCommand>().Select(o => o.FilePath).Distinct().ToList();

                // FFmpeg is only needed for video outputs (GIF/MP4/WebM); SVG/PNG/frames don't use it.
                string[] videoExts = [".gif", ".mp4", ".webm"];
                if (outputs.Any(o => videoExts.Contains(Path.GetExtension(o).ToLowerInvariant())))
                {
                    var missing = DependencyValidator.ValidateDependencies(requireFfmpeg: true);
                    if (missing.Count > 0)
                    {
                        AnsiConsole.MarkupLine("[bold red]Error:[/] Missing required dependencies:");
                        foreach (var dep in missing)
                            AnsiConsole.MarkupLineInterpolated($"  [red]✗[/] {dep}");
                        return 1;
                    }
                }

                // Record the tape (in-process PTY + VT engine).
                RecordingSession.Result? result = null;
                await AnsiConsole.Status()
                    .StartAsync("Initializing...", async ctx =>
                    {
                        var progress = new Progress<string>(status => ctx.Status(status));

                        var session = new RecordingSession(options);
                        result = await session.RecordAsync(commands, outputs, options.Framerate, progress, cancellationToken);
                    });

                // Display results
                AnsiConsole.MarkupLine("[green]✓[/] Recording complete");
                AnsiConsole.MarkupLineInterpolated($"[dim]Frames captured:[/] {result!.FrameCount}");
                AnsiConsole.MarkupLineInterpolated($"[dim]Duration:[/] {result.DurationSeconds:F2}s");

                foreach (var skipped in result.UnsupportedOutputs)
                    AnsiConsole.MarkupLineInterpolated($"[yellow]⚠[/] Skipped [bold]{Path.GetFileName(skipped)}[/] — vcr supports .svg/.gif/.mp4/.webm/.png and frame directories.");

                if (result.OutputFiles.Count > 0)
                {
                    AnsiConsole.WriteLine();
                    AnsiConsole.MarkupLine("[green]✓[/] Videos rendered:");
                    foreach (var outputFile in result.OutputFiles)
                    {
                        // Check if output is a directory (e.g., frames encoder)
                        if (Directory.Exists(outputFile))
                        {
                            var fileCount = Directory.GetFiles(outputFile).Length;
                            var dirName = Path.GetFileName(outputFile.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)) + "/";
                            AnsiConsole.MarkupLineInterpolated($"  [dim]•[/] {dirName} ({fileCount} files)");
                        }
                        else
                        {
                            var fileName = Path.GetFileName(outputFile);
                            var fileSize = new FileInfo(outputFile).Length / 1024.0; // KB
                            AnsiConsole.MarkupLineInterpolated($"  [dim]•[/] {fileName} ({fileSize:F1} KB)");
                        }
                    }
                }

                if (result.ScreenshotFiles.Count > 0)
                {
                    AnsiConsole.WriteLine();
                    AnsiConsole.MarkupLine("[green]✓[/] Screenshots captured:");
                    foreach (var screenshotFile in result.ScreenshotFiles)
                    {
                        var fileName = Path.GetFileName(screenshotFile);
                        var fileSize = new FileInfo(screenshotFile).Length / 1024.0; // KB
                        AnsiConsole.MarkupLineInterpolated($"  [dim]•[/] {fileName} ({fileSize:F1} KB)");
                    }
                }

                return 0;
            }
            catch (TapeParseException ex)
            {
                ErrorReporter.DisplayParseError(ex, settings.TapeFile);
                return 1;
            }
            catch (VcrConfigException ex)
            {
                var where = ex.SourcePath is null ? "" : $" ({ex.SourcePath}{(ex.Line > 0 ? $":{ex.Line}" : "")})";
                AnsiConsole.MarkupLineInterpolated($"[bold red]Config error:[/]{where} {ex.Message}");
                return 1;
            }
            catch (Exception ex)
            {
                AnsiConsole.MarkupLineInterpolated($"[bold red]Error:[/] {ex.Message}");
                if (ex.InnerException != null)
                {
                    AnsiConsole.MarkupLineInterpolated($"[dim]{ex.InnerException.Message}[/]");
                }
                return 1;
            }
        }
        finally
        {
            VcrLogger.Close();
        }
    }

    /// <summary>
    /// Turns one <c>--set KEY=VALUE</c> into the same <see cref="SetCommand"/> a tape line
    /// <c>Set KEY VALUE</c> would produce, by running it through the tape parser. That gives CLI
    /// overrides the tape's rules: an unknown or removed key is an error (with a suggestion), and
    /// values use tape syntax (<c>2s</c>, <c>500ms</c>, <c>true</c>, bare words). A value the grammar
    /// cannot read as a single bare token (a path, a theme name with a space) is taken as a literal string.
    /// </summary>
    internal static SetCommand ParseCliSet(string key, string value)
    {
        var parser = new TapeParser();

        if (!TapeParser.IsKnownSetting(key))
        {
            try
            {
                parser.ParseTape($"Set {key} 1"); // throws with the "Did you mean ...?" suggestion
            }
            catch (TapeParseException ex)
            {
                throw new InvalidOperationException($"--set {key}={value}: {ex.Message}");
            }

            throw new InvalidOperationException($"--set {key}={value}: unknown setting name '{key}'");
        }

        try
        {
            var parsed = parser.ParseTape($"Set {key} {value}");
            if (parsed is [SetCommand single])
                return new SetCommand(single.SettingName, single.Value, lineNumber: 0);
        }
        catch (TapeParseException)
        {
            // Not a single bare token — fall through and treat the value as a literal string.
        }

        return new SetCommand(key, value, lineNumber: 0);
    }

    /// <summary>
    /// Applies command-line overrides to the parsed tape file commands.
    /// CLI SET commands override tape file SET commands.
    /// CLI Output commands are appended to tape file Output commands.
    /// </summary>
    private static List<Core.Parsing.Ast.ICommand> ApplyCliOverrides(List<Core.Parsing.Ast.ICommand> tapeCommands, Settings settings)
    {
        var result = new List<Core.Parsing.Ast.ICommand>(tapeCommands);

        // Apply SET overrides: remove tape file SET commands that match CLI keys
        if (settings.SetOverrides != null && settings.SetOverrides.Count != 0)
        {
            var cliSetKeys = settings.SetOverrides.Select(g => g.Key.ToLowerInvariant()).ToHashSet();

            // Remove SET commands from tape that CLI overrides
            result.RemoveAll(cmd =>
                cmd is SetCommand setCmd &&
                cliSetKeys.Contains(setCmd.SettingName.ToLowerInvariant()));

            // Add CLI SET commands at the beginning (before any action commands)
            var cliSetCommands = settings.SetOverrides
                .Select(group => ParseCliSet(group.Key, group.First()))
                .ToList<Core.Parsing.Ast.ICommand>();

            // Find the insertion point (after existing SET/Output commands, before action commands)
            var insertIndex = 0;
            for (var i = 0; i < result.Count; i++)
            {
                if (result[i] is SetCommand or OutputCommand)
                {
                    insertIndex = i + 1;
                }
                else
                {
                    break;
                }
            }

            result.InsertRange(insertIndex, cliSetCommands);
        }

        // Append CLI Output commands
        if (settings.OutputFiles is { Length: > 0 })
        {
            var cliOutputCommands = settings.OutputFiles
                .Select(file => new OutputCommand(file))
                .ToList<Core.Parsing.Ast.ICommand>();

            // Find the insertion point (after all SET/Output commands, before action commands)
            var insertIndex = 0;
            for (var i = 0; i < result.Count; i++)
            {
                if (result[i] is SetCommand or OutputCommand)
                {
                    insertIndex = i + 1;
                }
                else
                {
                    break;
                }
            }

            result.InsertRange(insertIndex, cliOutputCommands);
        }

        return result;
    }
}
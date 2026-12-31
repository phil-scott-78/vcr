using Spectre.Console;
using Spectre.Console.Cli;
using VcrSharp.Cli.Helpers;
using VcrSharp.Core.Config;
using VcrSharp.Core.Parsing;
using VcrSharp.Core.Session;
using VcrSharp.Core.Settings;

namespace VcrSharp.Cli.Commands;

/// <summary>
/// Command to validate a tape file.
/// </summary>
public class ValidateCommand : AsyncCommand<ValidateCommand.Settings>
{
    /// <summary>
    /// Settings for the validate command.
    /// </summary>
    public class Settings : CommandSettings
    {
        /// <summary>
        /// Gets or sets the tape file path.
        /// </summary>
        [CommandArgument(0, "<tape-file>")]
        public string TapeFile { get; set; } = string.Empty;
    }

    /// <summary>
    /// Executes the validate command.
    /// </summary>
    public override async Task<int> ExecuteAsync(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        AnsiConsole.MarkupLine("[bold blue]VcrSharp[/] - Tape Validator");
        AnsiConsole.WriteLine();

        // Validate tape file exists
        if (!File.Exists(settings.TapeFile))
        {
            AnsiConsole.MarkupLineInterpolated($"[bold red]Error:[/] Tape file not found: {settings.TapeFile}");
            return 1;
        }

        // Parse and validate the tape file
        try
        {
            AnsiConsole.MarkupLineInterpolated($"[dim]Parsing:[/] {settings.TapeFile}");

            var parser = new TapeParser();
            var commands = await parser.ParseFileAsync(settings.TapeFile);

            // Surface deprecation guidance for the authored tape (non-fatal).
            var deprecations = SettingDeprecations.Collect(commands);
            foreach (var warning in deprecations)
                AnsiConsole.MarkupLineInterpolated($"[yellow]⚠ {warning}[/]");
            if (deprecations.Count > 0)
                AnsiConsole.WriteLine();

            // Expand the config layer so Use/preset/macro references are validated too.
            commands = PresetResolver.ResolveWithDiscovery(commands, settings.TapeFile);

            // Apply the settings the way a recording would, so a bad value or an out-of-range
            // setting fails here instead of passing validation and failing (or misbehaving) at record time.
            var settingErrors = SessionOptions.FromCommands(commands).Validate();
            if (settingErrors.Count > 0)
            {
                AnsiConsole.MarkupLine("[bold red]Error:[/] Invalid settings:");
                foreach (var error in settingErrors)
                    AnsiConsole.MarkupLineInterpolated($"  [red]✗[/] {error}");
                return 1;
            }

            AnsiConsole.MarkupLineInterpolated($"[green]✓[/] Successfully parsed {commands.Count} command(s)");
            AnsiConsole.WriteLine();

            // Display summary
            var table = new Table();
            table.Border(TableBorder.Rounded);
            table.AddColumn("[bold]Command Type[/]");
            table.AddColumn("[bold]Count[/]");

            var commandGroups = commands
                .GroupBy(c => c.GetType().Name.Replace("Command", ""))
                .OrderByDescending(g => g.Count());

            foreach (var group in commandGroups)
            {
                table.AddRow(group.Key, group.Count().ToString());
            }

            AnsiConsole.Write(table);

            AnsiConsole.WriteLine();
            AnsiConsole.MarkupLine("[green]✓[/] Tape file is valid!");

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
            return 1;
        }
    }
}
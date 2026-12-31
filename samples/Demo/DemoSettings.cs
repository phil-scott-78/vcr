using System.ComponentModel;
using Spectre.Console;
using Spectre.Console.Cli;

namespace VcrSharp.Demo;

/// <summary>
/// Options shared by every subcommand. They keep a recording reproducible: the same
/// flags always produce the same bytes, paced the same way.
/// </summary>
public class DemoSettings : CommandSettings
{
    [CommandOption("--colors <SYSTEM>")]
    [Description("Color system to emit: 16 (default, theme-repaintable), 256, or truecolor.")]
    [DefaultValue("16")]
    public string Colors { get; init; } = "16";

    [CommandOption("--delay <MS>")]
    [Description("Delay between animation steps, in milliseconds.")]
    [DefaultValue(60)]
    public int Delay { get; init; } = 60;

    [CommandOption("--steps <N>")]
    [Description("Number of steps an animated demo runs for.")]
    [DefaultValue(40)]
    public int Steps { get; init; } = 40;

    [CommandOption("--seed <N>")]
    [Description("Seed for any pseudo-random content, so demos stay reproducible.")]
    [DefaultValue(1)]
    public int Seed { get; init; } = 1;

    /// <summary>
    /// Builds an <see cref="IAnsiConsole"/> with ANSI + the requested color system forced on,
    /// and installs it as the ambient <see cref="AnsiConsole.Console"/>. ANSI is forced because
    /// under VCR#'s pseudo-terminal Spectre would otherwise sometimes downgrade.
    /// </summary>
    public IAnsiConsole CreateConsole()
    {
        var colorSystem = Colors.Trim().ToLowerInvariant() switch
        {
            "256" or "8bit" or "eightbit" => ColorSystemSupport.EightBit,
            "truecolor" or "tc" or "24bit" or "true" => ColorSystemSupport.TrueColor,
            _ => ColorSystemSupport.Standard,
        };

        var console = AnsiConsole.Create(new AnsiConsoleSettings
        {
            Ansi = AnsiSupport.Yes,
            ColorSystem = colorSystem,
            Interactive = InteractionSupport.Yes,
            Out = new AnsiConsoleOutput(Console.Out),
        });

        AnsiConsole.Console = console;
        return console;
    }
}

/// <summary>
/// Raw ANSI SGR helpers, used where Spectre's <c>Decoration</c> set is too small
/// (it has no overline) or where exact 16-color codes are the point of the demo.
/// </summary>
internal static class Ansi
{
    public const string Esc = "\x1b";

    /// <summary>Wraps <paramref name="text"/> in an SGR sequence and a reset.</summary>
    public static string Sgr(string codes, string text) => $"{Esc}[{codes}m{text}{Esc}[0m";

    /// <summary>Converts an HSV color (h in degrees, s/v in 0..1) to 8-bit RGB.</summary>
    public static (int R, int G, int B) HsvToRgb(double h, double s, double v)
    {
        h = ((h % 360) + 360) % 360;
        var c = v * s;
        var x = c * (1 - Math.Abs((h / 60.0) % 2 - 1));
        var m = v - c;
        var (r, g, b) = h switch
        {
            < 60 => (c, x, 0.0),
            < 120 => (x, c, 0.0),
            < 180 => (0.0, c, x),
            < 240 => (0.0, x, c),
            < 300 => (x, 0.0, c),
            _ => (c, 0.0, x),
        };
        return ((int)Math.Round((r + m) * 255), (int)Math.Round((g + m) * 255), (int)Math.Round((b + m) * 255));
    }
}

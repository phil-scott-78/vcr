using System.ComponentModel;
using System.Text;
using Spectre.Console;
using Spectre.Console.Cli;

namespace VcrSharp.Demo.Commands;

// Static demos. These render once and exit, so they are the subjects for
// `Set Mode static` SVG/PNG widgets, theme galleries, and glyph-rendering demos.

/// <summary>A bordered, colorized table — the canonical embeddable "doc widget".</summary>
public sealed class TableCommand : Command<TableCommand.Settings>
{
    public sealed class Settings : DemoSettings
    {
        [CommandOption("--border <STYLE>")]
        [Description("Border style: rounded (default), heavy, double, square, ascii, markdown, minimal, none.")]
        [DefaultValue("rounded")]
        public string Border { get; init; } = "rounded";
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var console = settings.CreateConsole();

        var border = settings.Border.Trim().ToLowerInvariant() switch
        {
            "heavy" => TableBorder.Heavy,
            "double" => TableBorder.Double,
            "square" => TableBorder.Square,
            "ascii" => TableBorder.Ascii,
            "markdown" => TableBorder.Markdown,
            "minimal" => TableBorder.Minimal,
            "none" => TableBorder.None,
            _ => TableBorder.Rounded,
        };

        var table = new Table()
            .Border(border)
            .Title("[bold]VCR# output formats[/]")
            .Caption("[grey]green = supported · red = not available[/]");

        table.AddColumn("[bold]Format[/]");
        table.AddColumn(new TableColumn("[bold]Animated[/]").Centered());
        table.AddColumn(new TableColumn("[bold]Transparency[/]").Centered());
        table.AddColumn(new TableColumn("[bold]Needs FFmpeg[/]").Centered());

        (string fmt, bool anim, bool alpha, bool ffmpeg)[] rows =
        [
            (".svg", true, true, false),
            (".png", false, true, false),
            ("frames/", true, true, false),
            (".gif", true, false, true),
            (".mp4", true, false, true),
            (".webm", true, true, true),
        ];

        foreach (var (fmt, anim, alpha, ffmpeg) in rows)
        {
            table.AddRow(
                $"[aqua]{fmt}[/]",
                Mark(anim),
                Mark(alpha),
                ffmpeg ? "[yellow]yes[/]" : "[green]no[/]");
        }

        console.Write(table);
        return 0;

        static string Mark(bool ok) => ok ? "[green]:check_mark:[/]" : "[red]:cross_mark:[/]";
    }
}

/// <summary>Every SGR text attribute, emitted as raw escapes for exact fidelity.</summary>
public sealed class SgrCommand : Command<DemoSettings>
{
    public override int Execute(CommandContext context, DemoSettings settings, CancellationToken cancellationToken)
    {
        // Raw SGR so we can exercise overline (53) and conceal (8), which Spectre's
        // Decoration set does not expose. 16-color codes (3x/4x) let a theme repaint them.
        var w = Console.Out;
        w.WriteLine("SGR text-attribute sampler");
        w.WriteLine();
        w.WriteLine($"  {Ansi.Sgr("1", "bold")}    {Ansi.Sgr("2", "dim")}    {Ansi.Sgr("3", "italic")}    {Ansi.Sgr("4", "underline")}");
        w.WriteLine($"  {Ansi.Sgr("9", "strikethrough")}   {Ansi.Sgr("53", "overline")}   {Ansi.Sgr("7", " reverse ")}   {Ansi.Sgr("8", "concealed")} (between)");
        w.WriteLine();
        w.WriteLine($"  combos: {Ansi.Sgr("1;4", "bold+underline")}   {Ansi.Sgr("4;9", "underline+strike")}   {Ansi.Sgr("1;4;53", "bold+underline+overline")}");
        w.WriteLine($"          {Ansi.Sgr("7;2", " reverse+dim ")}   {Ansi.Sgr("7;1;31", " reverse+bold+red ")}");
        w.WriteLine();
        w.Write("  fg:");
        for (var i = 0; i < 8; i++) w.Write($" {Ansi.Sgr($"3{i}", "██")}");
        w.WriteLine();
        w.Write("  bg:");
        for (var i = 0; i < 8; i++) w.Write($" {Ansi.Sgr($"4{i}", "  ")}");
        w.WriteLine();
        return 0;
    }
}

/// <summary>The 16 ANSI colors as swatches, so a theme's palette is visible.</summary>
public sealed class PaletteCommand : Command<DemoSettings>
{
    public override int Execute(CommandContext context, DemoSettings settings, CancellationToken cancellationToken)
    {
        string[] names = ["black", "red", "green", "yellow", "blue", "magenta", "cyan", "white"];
        var w = Console.Out;
        w.WriteLine("16 ANSI colors (a theme repaints these)");
        w.WriteLine();
        for (var i = 0; i < 8; i++)
        {
            // normal (3x fg / 4x bg) and bright (9x fg / 10x bg)
            var normal = $"{Ansi.Sgr($"4{i}", "      ")} {Ansi.Sgr($"3{i}", "text")}";
            var bright = $"{Ansi.Sgr($"10{i}", "      ")} {Ansi.Sgr($"9{i}", "text")}";
            w.WriteLine($"  {names[i],-8} {normal}    bright  {bright}");
        }
        w.WriteLine();
        w.WriteLine($"  {Ansi.Sgr("1", "bold")}   {Ansi.Sgr("2", "dim")}   {Ansi.Sgr("3", "italic")}   {Ansi.Sgr("4", "underline")}");
        return 0;
    }
}

/// <summary>A Figlet banner and a bordered panel — a landing hero / chrome subject.</summary>
public sealed class HeroCommand : Command<HeroCommand.Settings>
{
    public sealed class Settings : DemoSettings
    {
        [CommandOption("--text <TEXT>")]
        [Description("Banner text.")]
        [DefaultValue("VCR#")]
        public string Text { get; init; } = "VCR#";

        [CommandOption("--subtitle <TEXT>")]
        [Description("Panel subtitle.")]
        [DefaultValue("record your terminal as code")]
        public string Subtitle { get; init; } = "record your terminal as code";
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var console = settings.CreateConsole();

        console.Write(new FigletText(settings.Text).Color(Color.Aqua));
        console.Write(new Panel(new Markup($"[grey]{settings.Subtitle.EscapeMarkup()}[/]\n[aqua]one .tape file[/] → [green]SVG[/] · [green]GIF[/] · [green]MP4[/] · [green]WebM[/] · [green]PNG[/]"))
        {
            Border = BoxBorder.Rounded,
            Padding = new Padding(2, 0, 2, 0),
        }.BorderColor(Color.Aqua));
        return 0;
    }
}

/// <summary>A bar chart — block glyphs plus colors.</summary>
public sealed class ChartCommand : Command<DemoSettings>
{
    public override int Execute(CommandContext context, DemoSettings settings, CancellationToken cancellationToken)
    {
        var console = settings.CreateConsole();
        var chart = new BarChart()
            .Width(60)
            .Label("[bold]Frames captured per format[/]")
            .CenterLabel()
            .AddItem("svg", 124, Color.Aqua)
            .AddItem("gif", 98, Color.Green)
            .AddItem("mp4", 98, Color.Yellow)
            .AddItem("webm", 98, Color.Fuchsia)
            .AddItem("png", 1, Color.Red);
        console.Write(chart);
        return 0;
    }
}

/// <summary>A smooth truecolor ramp — the subject for GIF MaxColors banding.</summary>
public sealed class GradientCommand : Command<DemoSettings>
{
    public override int Execute(CommandContext context, DemoSettings settings, CancellationToken cancellationToken)
    {
        // Always truecolor: a smooth ramp is the whole point, regardless of --colors.
        var width = SafeWidth();
        var w = Console.Out;
        w.WriteLine("truecolor ramp — quantize to a small GIF palette to see banding");
        for (var row = 0; row < 3; row++)
        {
            var sb = new StringBuilder();
            for (var x = 0; x < width; x++)
            {
                var (r, g, b) = Ansi.HsvToRgb(360.0 * x / Math.Max(1, width - 1), 0.85, 0.95);
                sb.Append($"{Ansi.Esc}[48;2;{r};{g};{b}m ");
            }
            sb.Append($"{Ansi.Esc}[0m");
            w.WriteLine(sb.ToString());
        }
        return 0;

        static int SafeWidth()
        {
            try
            {
                var cols = Console.WindowWidth;
                return cols is > 0 and <= 400 ? cols : 80;
            }
            catch
            {
                return 80;
            }
        }
    }
}

/// <summary>A powerline prompt of arrow separators — powerline glyph paths.</summary>
public sealed class PowerlineCommand : Command<DemoSettings>
{
    public override int Execute(CommandContext context, DemoSettings settings, CancellationToken cancellationToken)
    {
        const string sep = ""; // powerline right-arrow separator
        // (text, color index 0..7, bright?)
        (string text, int idx, bool bright)[] segs =
        [
            ("  main ", 4, false), // branch glyph + blue
            (" VcrSharp ", 5, true),      // bright magenta
            (" ✔ build ", 2, false), // check + green
        ];

        var w = Console.Out;
        w.WriteLine("powerline prompt (E0B0 separators):");
        w.WriteLine();
        w.Write("  ");
        for (var i = 0; i < segs.Length; i++)
        {
            var (text, idx, bright) = segs[i];
            var bg = (bright ? 100 : 40) + idx;
            w.Write($"{Ansi.Esc}[97;{bg}m{text}");

            // Separator: this segment's bg becomes the arrow's fg; the next segment's bg
            // (or the default bg at the end) becomes the arrow's bg.
            var arrowFg = (bright ? 90 : 30) + idx;
            if (i + 1 < segs.Length)
            {
                var (_, nidx, nbright) = segs[i + 1];
                var nbg = (nbright ? 100 : 40) + nidx;
                w.Write($"{Ansi.Esc}[{arrowFg};{nbg}m{sep}");
            }
            else
            {
                w.Write($"{Ansi.Esc}[{arrowFg};49m{sep}{Ansi.Esc}[0m");
            }
        }
        w.WriteLine();
        return 0;
    }
}

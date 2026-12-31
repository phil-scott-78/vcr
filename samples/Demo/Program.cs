using Spectre.Console.Cli;
using VcrSharp.Demo.Commands;

// vcrdemo — a small Spectre.Console.Cli app whose subcommands emit deterministic,
// paced terminal output for the VCR# documentation recordings. See Demo.csproj for
// how the docs tapes invoke it. Run `vcrdemo --help` to list the subcommands.
var app = new CommandApp();
app.Configure(config =>
{
    config.SetApplicationName("vcrdemo");

    // Animated demos — drive in-place redraws so a recording shows motion.
    config.AddCommand<ProgressCommand>("progress")
        .WithDescription("A multi-task progress bar (Framerate / PlaybackSpeed / never-miss-a-frame).");
    config.AddCommand<LiveCommand>("live")
        .WithDescription("A live-updating table that redraws in place (Wait+Screen / KeyPaceMs).");
    config.AddCommand<StatusCommand>("status")
        .WithDescription("A spinner cycling through transient status lines (Wait+Screen / Hide+Show).");
    config.AddCommand<EmitCommand>("emit")
        .WithDescription("Print N lines on a timer, optionally after a startup delay (Wait /regex/ / timing).");

    // Static demos — render once, ideal for `Mode static` SVG/PNG widgets.
    config.AddCommand<TableCommand>("table")
        .WithDescription("A bordered table (box-drawing glyphs / Cols / Size fit / Padding).");
    config.AddCommand<SgrCommand>("sgr")
        .WithDescription("Every SGR text attribute, for SVG-vs-raster style fidelity.");
    config.AddCommand<PaletteCommand>("palette")
        .WithDescription("The 16 ANSI colors, so each theme's palette is visible.");
    config.AddCommand<HeroCommand>("hero")
        .WithDescription("A Figlet banner + panel (landing hero / raster chrome / transparency).");
    config.AddCommand<ChartCommand>("chart")
        .WithDescription("A bar chart (block glyphs / colors).");
    config.AddCommand<GradientCommand>("gradient")
        .WithDescription("A smooth truecolor ramp (GIF MaxColors banding).");
    config.AddCommand<PowerlineCommand>("powerline")
        .WithDescription("A powerline prompt of arrow separators (powerline glyph paths).");

    // Interactive demos — driven by Key/Type input from a tape.
    config.AddCommand<PromptCommand>("prompt")
        .WithDescription("A selection prompt navigated with arrow keys + Enter (modifier chords / vcr record).");
    config.AddCommand<AskCommand>("ask")
        .WithDescription("Does setup work, then a text prompt to type into (Wait /prompt/ then Type).");
});

return app.Run(args);

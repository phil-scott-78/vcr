using Spectre.Console;
using Spectre.Console.Cli;

namespace VcrSharp.Demo.Commands;

/// <summary>
/// A selection prompt driven by arrow keys + Enter from a tape — the subject for
/// keyboard / modifier-chord demos and <c>vcr record</c> round-trips.
/// </summary>
public sealed class PromptCommand : Command<DemoSettings>
{
    private static readonly string[] Choices =
    [
        "SVG — scalable, no FFmpeg",
        "GIF — universal, needs FFmpeg",
        "MP4 — small, opaque",
        "WebM — small, keeps transparency",
        "PNG — a single still frame",
    ];

    public override int Execute(CommandContext context, DemoSettings settings, CancellationToken cancellationToken)
    {
        var console = settings.CreateConsole();

        // When input is redirected (e.g. a smoke test, not a real PTY) a prompt would
        // block forever, so render a static preview and pick the first choice instead.
        if (Console.IsInputRedirected)
        {
            console.MarkupLine("[bold]Pick an output format[/] [grey](non-interactive preview)[/]");
            foreach (var choice in Choices)
            {
                console.MarkupLine($"  [grey]>[/] {choice.EscapeMarkup()}");
            }

            console.MarkupLine($"[green]Selected:[/] {Choices[0].EscapeMarkup()}");
            return 0;
        }

        var selected = console.Prompt(
            new SelectionPrompt<string>()
                .Title("[bold]Pick an output format[/]")
                .PageSize(10)
                .HighlightStyle(Style.Parse("black on aqua"))
                .AddChoices(Choices));

        console.MarkupLine($"[green]Selected:[/] {selected.EscapeMarkup()}");
        return 0;
    }
}

/// <summary>
/// Does a little setup work, then asks a text prompt and acts on the answer — the subject for the
/// canonical <c>Wait /prompt/</c> pattern. A tape cannot type the answer until the prompt is on
/// screen, and the work before it takes an unpredictable beat, so a fixed <c>Sleep</c> is fragile
/// where a <c>Wait</c> on the prompt text is exact.
/// </summary>
public sealed class AskCommand : Command<DemoSettings>
{
    public override int Execute(CommandContext context, DemoSettings settings, CancellationToken cancellationToken)
    {
        var console = settings.CreateConsole();

        // A short bit of "work" so the prompt only appears after a beat — exactly the moment a guessed
        // Sleep would be fragile and a Wait on the prompt shines.
        string[] steps = ["Checking .NET SDK", "Restoring templates", "Preparing workspace"];
        foreach (var step in steps)
        {
            if (cancellationToken.IsCancellationRequested) return 0;
            console.MarkupLine($"[grey]•[/] {step}…");
            Thread.Sleep(Math.Max(120, settings.Delay * 4));
        }

        console.MarkupLine("[green]✓[/] Environment ready.");
        console.WriteLine();

        // No real PTY (redirected input, e.g. a smoke test) → a prompt would block forever. Render a
        // deterministic preview and move on, mirroring PromptCommand.
        if (Console.IsInputRedirected)
        {
            console.MarkupLine("[aqua]?[/] Project name [grey](non-interactive preview)[/]: vcr-demo");
            console.MarkupLine("[green]✓[/] Created project [aqua]vcr-demo[/].");
            return 0;
        }

        var name = console.Prompt(new TextPrompt<string>("[aqua]?[/] Project name:"));
        console.MarkupLine($"[green]✓[/] Created project [aqua]{name.EscapeMarkup()}[/].");
        return 0;
    }
}

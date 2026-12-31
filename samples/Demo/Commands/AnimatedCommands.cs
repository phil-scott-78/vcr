using System.ComponentModel;
using Spectre.Console;
using Spectre.Console.Cli;

namespace VcrSharp.Demo.Commands;

// Animated demos. Each drives an in-place redraw so a VCR# recording shows motion;
// they are the subjects for Framerate / PlaybackSpeed / EndBuffer / Wait demos.

/// <summary>A multi-task progress bar that ticks at a known cadence.</summary>
public sealed class ProgressCommand : Command<DemoSettings>
{
    public override int Execute(CommandContext context, DemoSettings settings, CancellationToken cancellationToken)
    {
        var console = settings.CreateConsole();
        var steps = Math.Max(4, settings.Steps);

        console.Progress()
            .AutoClear(false)
            .HideCompleted(false)
            .Columns(
                new TaskDescriptionColumn(),
                new ProgressBarColumn(),
                new PercentageColumn(),
                new SpinnerColumn())
            .Start(ctx =>
            {
                var restore = ctx.AddTask("[green]Restoring packages[/]");
                var build = ctx.AddTask("[yellow]Building VcrSharp[/]");
                var test = ctx.AddTask("[aqua]Running tests[/]");

                // Rates are derived from --steps so the slowest task (tests) finishes
                // at roughly `steps` ticks; the others finish earlier, staggering nicely.
                var rTest = 100.0 / steps;
                var rBuild = 100.0 / (steps * 0.7);
                var rRestore = 100.0 / (steps * 0.45);

                while (!ctx.IsFinished && !cancellationToken.IsCancellationRequested)
                {
                    restore.Increment(rRestore);
                    build.Increment(rBuild);
                    test.Increment(rTest);
                    Thread.Sleep(settings.Delay);
                }
            });

        console.MarkupLine("[bold green]:check_mark_button: Build succeeded[/] — 3 of 3 tasks complete.");
        return 0;
    }
}

/// <summary>A live-updating table whose rows flip from queued to running to done.</summary>
public sealed class LiveCommand : Command<LiveCommand.Settings>
{
    public sealed class Settings : DemoSettings
    {
        [CommandOption("--fast")]
        [Description("Redraw quickly with many frames, to stress event-driven capture.")]
        public bool Fast { get; init; }
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var console = settings.CreateConsole();
        var delay = settings.Fast ? 24 : settings.Delay;
        var steps = settings.Fast ? Math.Max(24, settings.Steps) : Math.Max(8, settings.Steps);

        string[] jobs =
        [
            "Resolve dependencies",
            "Compile sources",
            "Link assembly",
            "Run unit tests",
            "Package artifact",
        ];

        console.Live(BuildTable(jobs, -1, steps))
            .AutoClear(false)
            .Start(ctx =>
            {
                for (var tick = 0; tick <= steps && !cancellationToken.IsCancellationRequested; tick++)
                {
                    ctx.UpdateTarget(BuildTable(jobs, tick, steps));
                    ctx.Refresh();
                    Thread.Sleep(delay);
                }
            });

        console.MarkupLine("[bold green]:check_mark_button: Pipeline complete[/] — all 5 jobs finished.");
        return 0;

        static Table BuildTable(string[] jobs, int tick, int steps)
        {
            var table = new Table().Border(TableBorder.Rounded).Title("[bold]build pipeline[/]");
            table.AddColumn("Job");
            table.AddColumn("Status");

            // Spread the jobs evenly across the run so each one is mid-flight at some point.
            var per = (double)steps / (jobs.Length + 1);
            for (var i = 0; i < jobs.Length; i++)
            {
                var doneAt = (i + 1) * per;
                var startAt = doneAt - per;
                var status = tick >= doneAt
                    ? "[green]:check_mark: done[/]"
                    : tick >= startAt
                        ? "[yellow]:hourglass_not_done: running[/]"
                        : "[grey]queued[/]";
                table.AddRow(jobs[i], status);
            }

            return table;
        }
    }
}

/// <summary>A spinner cycling through transient status messages.</summary>
public sealed class StatusCommand : Command<DemoSettings>
{
    public override int Execute(CommandContext context, DemoSettings settings, CancellationToken cancellationToken)
    {
        var console = settings.CreateConsole();

        string[] phases =
        [
            "Connecting to registry",
            "Fetching manifest",
            "Resolving versions",
            "Downloading packages",
            "Verifying checksums",
            "Writing lockfile",
        ];

        // Each phase dwells long enough to be legible; scale with --steps/--delay.
        var dwell = Math.Max(250, settings.Steps * settings.Delay / phases.Length);

        console.Status()
            .Spinner(Spinner.Known.Dots)
            .SpinnerStyle(Style.Parse("green"))
            .Start("Starting up", ctx =>
            {
                foreach (var phase in phases)
                {
                    if (cancellationToken.IsCancellationRequested) break;
                    ctx.Status($"{phase}…");
                    Thread.Sleep(dwell);
                }
            });

        console.MarkupLine("[bold green]:check_mark_button: Ready[/] — 6 packages installed.");
        return 0;
    }
}

/// <summary>Prints lines on a timer — the subject for Wait /regex/ and timing knobs.</summary>
public sealed class EmitCommand : Command<EmitCommand.Settings>
{
    public sealed class Settings : DemoSettings
    {
        [CommandOption("--lines <N>")]
        [Description("How many lines to print (ignored with --forever).")]
        [DefaultValue(10)]
        public int Lines { get; init; } = 10;

        [CommandOption("--startup-delay <MS>")]
        [Description("Pause before printing the first line, to mimic a slow-starting program.")]
        [DefaultValue(0)]
        public int StartupDelay { get; init; }

        [CommandOption("--then-ready")]
        [Description("After the last line, print a deterministic 'ready in <ms>ms' sentinel for Wait /ready/.")]
        public bool ThenReady { get; init; }

        [CommandOption("--forever")]
        [Description("Print lines until interrupted (drive with Ctrl+C from a tape).")]
        public bool Forever { get; init; }
    }

    public override int Execute(CommandContext context, Settings settings, CancellationToken cancellationToken)
    {
        var console = settings.CreateConsole();

        if (settings.StartupDelay > 0)
        {
            console.MarkupLine($"[grey](warming up for {settings.StartupDelay}ms…)[/]");
            Thread.Sleep(settings.StartupDelay);
        }

        if (settings.Forever)
        {
            var i = 1;
            while (!cancellationToken.IsCancellationRequested)
            {
                console.MarkupLine($"[grey]line[/] [aqua]{i,4}[/] — still running, press [yellow]Ctrl+C[/] to stop");
                i++;
                Thread.Sleep(settings.Delay);
            }

            console.MarkupLine("[bold red]^C[/] interrupted.");
            return 0;
        }

        var lines = Math.Max(1, settings.Lines);
        for (var i = 1; i <= lines && !cancellationToken.IsCancellationRequested; i++)
        {
            console.MarkupLine($"[grey]line[/] [aqua]{i,4}[/] of [aqua]{lines}[/]");
            Thread.Sleep(settings.Delay);
        }

        if (settings.ThenReady)
        {
            // Deterministic: derived from the schedule, not a measured clock.
            var elapsed = lines * settings.Delay + settings.StartupDelay;
            console.MarkupLine($"[bold green]ready in {elapsed}ms[/]");
        }

        return 0;
    }
}

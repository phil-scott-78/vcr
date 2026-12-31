using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using VcrSharp.Core.Parsing;
using VcrSharp.Core.Parsing.Ast;
using VcrSharp.Core.Settings;

namespace VcrSharp.Core.Session;

/// <summary>
/// Configuration options for a VCR recording session.
/// </summary>
public class SessionOptions
{
    /// <summary>
    /// Gets the default shell for the current platform.
    /// </summary>
    private static readonly string DefaultShellValue = GetPlatformDefaultShell();

    // Terminal Dimensions

    /// <summary>
    /// Gets or sets the terminal width in pixels.
    /// Only used if Cols is not specified.
    /// </summary>
    public int Width { get; set; } = 1200;

    /// <summary>
    /// Gets or sets the terminal height in pixels.
    /// Only used if Rows is not specified.
    /// </summary>
    public int Height { get; set; } = 600;

    /// <summary>
    /// Gets or sets the number of terminal columns (character width).
    /// When specified, overrides Width and auto-calculates viewport dimensions.
    /// </summary>
    public int? Cols { get; set; }

    /// <summary>
    /// Gets or sets the number of terminal rows (character height).
    /// When specified, overrides Height and auto-calculates viewport dimensions.
    /// </summary>
    public int? Rows { get; set; }

    /// <summary>
    /// Gets or sets whether SVG output is cropped to the measured content extent
    /// (trailing blank rows and right-side blank columns are trimmed, and the inner
    /// clip-path is relaxed so the last row is never shaved). Lets you over-provision
    /// Cols/Rows and let the renderer size the SVG to actual content. Defaults to false.
    /// Only affects SVG output (Screenshot .svg and animated Output .svg).
    /// </summary>
    public bool FitToContent { get; set; }

    /// <summary>
    /// Gets or sets whether fit-to-content crops only the height, keeping the full grid
    /// width (Cols × cell width). Set via <c>Set Size "fit-height"</c>. Use this to keep a
    /// uniform width across a batch of screenshots — so apparent font size stays constant
    /// when they are scaled to a fixed display width — while still trimming trailing blank
    /// rows. Implies <see cref="FitToContent"/>. Defaults to false.
    /// </summary>
    public bool FitHeightOnly { get; set; }

    // Font Settings

    /// <summary>
    /// Gets or sets the font size in pixels.
    /// </summary>
    public int FontSize { get; set; } = 22;

    /// <summary>
    /// Gets or sets the font family name.
    /// </summary>
    public string FontFamily { get; set; } = "monospace";

    /// <summary>
    /// Gets or sets the letter spacing multiplier.
    /// </summary>
    public float LetterSpacing { get; set; } = 1.0f;

    /// <summary>
    /// Gets or sets the line height multiplier.
    /// </summary>
    public float LineHeight { get; set; } = 1.0f;

    /// <summary>
    /// Gets or sets an explicit rendered cell width in pixels.
    /// If null, the SVG encoder estimates it from FontSize.
    /// </summary>
    public double? ActualCellWidth { get; set; }

    /// <summary>
    /// Gets or sets an explicit rendered cell height in pixels.
    /// If null, the SVG encoder estimates it from FontSize.
    /// </summary>
    public double? ActualCellHeight { get; set; }

    // Video Settings

    /// <summary>
    /// Gets or sets the recording framerate (1-120 fps).
    /// </summary>
    public int Framerate { get; set; } = 50;

    /// <summary>
    /// Gets or sets the playback speed multiplier.
    /// </summary>
    public float PlaybackSpeed { get; set; } = 1.0f;

    /// <summary>
    /// Gets or sets the loop offset in seconds (for GIFs).
    /// </summary>
    public float LoopOffset { get; set; }

    /// <summary>
    /// Gets or sets whether animated output (SVG, GIF) loops forever. When false, the
    /// reveal plays once and holds the final frame (SVG repeatCount=1 + fill=freeze;
    /// GIF plays once). Ignored when <see cref="LoopCount"/> is set. Defaults to true.
    /// </summary>
    public bool Loop { get; set; } = true;

    /// <summary>
    /// Gets or sets an explicit loop count for animated output. When set, the animation
    /// plays this many times then holds the final frame (overrides <see cref="Loop"/>).
    /// Null means use the <see cref="Loop"/> flag. Must be greater than 0.
    /// </summary>
    public int? LoopCount { get; set; }

    /// <summary>
    /// Gets or sets the maximum colors for GIF palette generation (1-256).
    /// </summary>
    public int MaxColors { get; set; } = 256;

    // Styling

    /// <summary>
    /// Gets or sets the terminal theme.
    /// </summary>
    public Theme Theme { get; set; } = BuiltinThemes.Default;

    /// <summary>
    /// Gets or sets the padding in pixels around the terminal.
    /// </summary>
    public int Padding { get; set; }

    /// <summary>
    /// Gets or sets whether the cursor should blink.
    /// </summary>
    public bool CursorBlink { get; set; } = true;

    /// <summary>
    /// Gets or sets whether the cursor should be disabled in output.
    /// When true, the cursor is not rendered in screenshots or SVG/raster output.
    /// </summary>
    public bool DisableCursor { get; set; }

    /// <summary>
    /// Gets or sets whether the terminal background should be transparent.
    /// When true, output uses a transparent background color.
    /// </summary>
    public bool TransparentBackground { get; set; }

    /// <summary>
    /// Gets or sets whether SVG output emits theme colors as CSS custom properties
    /// (e.g. fill:var(--vcr-green,#98c379)) with a :root palette block, instead of literal hex.
    /// When true, the embedding page can recolor or light/dark-swap the SVG via CSS variables
    /// with no regeneration. Defaults to false (literal hex, byte-identical to legacy output).
    /// Only affects SVG output; 256-color and truecolor cells stay literal.
    /// </summary>
    public bool CssVariables { get; set; }

    /// <summary>
    /// Gets or sets whether SVG output includes explicit intrinsic width/height (px)
    /// attributes on the root &lt;svg&gt; element (in addition to viewBox), so an
    /// &lt;img&gt; embed has a stable intrinsic size. Defaults to true.
    /// </summary>
    public bool SvgIntrinsicSize { get; set; } = true;

    /// <summary>
    /// Gets or sets whether SVG output emits machine-readable metadata on the root
    /// &lt;svg&gt; element (data-cols, data-rows, data-font-size, data-cell-width,
    /// data-cell-height, data-padding) so a consumer can compute exact display size
    /// without reverse-engineering the viewBox. Defaults to true.
    /// </summary>
    public bool SvgMetadata { get; set; } = true;

    // Behavior

    /// <summary>
    /// Gets or sets the shell to use for the session.
    /// Defaults to platform-appropriate shell: pwsh/powershell/cmd on Windows, bash on Unix.
    /// </summary>
    public string Shell { get; set; } = DefaultShellValue;

    /// <summary>
    /// Gets or sets the working directory for the terminal session.
    /// If not specified, defaults to the current directory where the command is run.
    /// </summary>
    public string? WorkingDirectory { get; set; }

    /// <summary>
    /// Gets or sets the typing speed delay between characters.
    /// </summary>
    public TimeSpan TypingSpeed { get; set; } = TimeSpan.FromMilliseconds(60);

    /// <summary>
    /// Gets or sets the timeout for Wait commands.
    /// </summary>
    public TimeSpan WaitTimeout { get; set; } = TimeSpan.FromSeconds(15);

    private Regex? _waitPattern;

    /// <summary>
    /// Gets or sets the regex pattern to detect shell prompt completion.
    /// If not explicitly set, uses the default pattern from the shell configuration.
    /// </summary>
    public Regex WaitPattern
    {
        get => _waitPattern ?? ShellConfiguration.GetConfiguration(Shell).DefaultPromptPattern;
        set => _waitPattern = value;
    }

    /// <summary>
    /// Gets or sets the inactivity timeout for detecting command completion.
    /// If terminal output doesn't change for this duration, command is considered complete.
    /// </summary>
    public TimeSpan InactivityTimeout { get; set; } = TimeSpan.FromSeconds(5);

    /// <summary>
    /// Gets or sets the maximum time to wait for terminal inactivity after Exec commands complete.
    /// This is separate from WaitTimeout to allow long-running programs.
    /// Use larger values for programs that take longer to complete execution.
    /// </summary>
    public TimeSpan MaxWaitForInactivity { get; set; } = TimeSpan.FromSeconds(120);

    /// <summary>
    /// Gets or sets the maximum time to wait for first terminal activity.
    /// Recording will start when the first buffer change is detected or this timeout is reached.
    /// </summary>
    public TimeSpan StartWaitTimeout { get; set; } = TimeSpan.FromSeconds(10);

    /// <summary>
    /// Gets or sets the amount of blank time to include before the first activity.
    /// Frames captured before (FirstActivity - StartBuffer) will be trimmed.
    /// </summary>
    public TimeSpan StartBuffer { get; set; } = TimeSpan.FromMilliseconds(0);

    /// <summary>
    /// Gets or sets how long the final frame is held: the recording ends this long after the last
    /// screen change (or the end of the tape's commands, if that is later). <c>HoldDuration</c> is an
    /// alias. Defaults to 1 second.
    /// </summary>
    public TimeSpan EndBuffer { get; set; } = TimeSpan.FromSeconds(1);

    /// <summary>
    /// Gets or sets the delay before executing Exec commands at startup.
    /// Allows time for the shell and terminal to fully initialize.
    /// </summary>
    public TimeSpan StartupDelay { get; set; } = TimeSpan.FromSeconds(3.5);

    /// <summary>
    /// Gets or sets whether the Screenshot command waits for the terminal buffer to settle
    /// (stop changing) before capturing. Lets a Screenshot taken right after an Exec command
    /// snapshot the finished output instead of an empty/partial screen. Defaults to false
    /// (capture immediately, legacy behavior).
    /// </summary>
    public bool ScreenshotWaitForInactivity { get; set; }

    /// <summary>
    /// Gets or sets how long the buffer must be unchanged for a Screenshot to consider it
    /// settled (used only when <see cref="ScreenshotWaitForInactivity"/> is true). Defaults to 500ms.
    /// </summary>
    public TimeSpan ScreenshotInactivityTimeout { get; set; } = TimeSpan.FromMilliseconds(500);

    /// <summary>
    /// Gets or sets static-output mode: run Exec, wait for output to settle, then emit a single
    /// static frame per Output (no SMIL animation, no frame-capture loop, no command echo).
    /// Requires every Output to be .svg or .png. Defaults to false.
    /// </summary>
    public bool StaticOutput { get; set; }

    /// <summary>
    /// Gets or sets the first frame number that was kept after trimming (original frame number before renumbering).
    /// Null if no trimming was performed. Set by VcrSession after frame trimming.
    /// </summary>
    public int? TrimmedFirstFrame { get; set; }

    /// <summary>
    /// Gets or sets the last frame number that was kept after trimming (original frame number before renumbering).
    /// Null if no trimming was performed. Set by VcrSession after frame trimming.
    /// </summary>
    public int? TrimmedLastFrame { get; set; }

    // Output

    /// <summary>
    /// Gets or sets the list of output file paths to generate.
    /// </summary>
    public List<string> OutputFiles { get; set; } = new();

    /// <summary>
    /// Whether the configured outputs require per-frame raster (PNG) capture. SVG output is
    /// rendered from lightweight terminal-content snapshots, so an SVG-only recording can skip
    /// the expensive per-frame canvas screenshot entirely. Returns true if any output is a
    /// non-SVG animation/image (GIF, MP4, WebM, PNG, or a frames directory).
    /// </summary>
    public bool RequiresRasterFrames
    {
        get
        {
            foreach (var file in OutputFiles)
            {
                if (!".svg".Equals(Path.GetExtension(file), StringComparison.OrdinalIgnoreCase))
                    return true;
            }

            return false;
        }
    }

    /// <summary>
    /// Gets or sets environment variables to set in the shell.
    /// </summary>
    public Dictionary<string, string> Environment { get; set; } = new();

    /// <summary>
    /// Validates the session options.
    /// </summary>
    /// <returns>A list of validation error messages, or empty if valid.</returns>
    public List<string> Validate()
    {
        var errors = new List<string>();

        if (Cols is <= 0 or > 10000)
            errors.Add("Cols must be between 1 and 10000");

        if (Rows is <= 0 or > 10000)
            errors.Add("Rows must be between 1 and 10000");

        if (!Cols.HasValue && Width <= 0)
            errors.Add("Width must be greater than 0");

        if (!Rows.HasValue && Height <= 0)
            errors.Add("Height must be greater than 0");

        if (FontSize <= 0)
            errors.Add("FontSize must be greater than 0");

        if (Framerate is < 1 or > 120)
            errors.Add("Framerate must be between 1 and 120");

        if (PlaybackSpeed <= 0)
            errors.Add("PlaybackSpeed must be greater than 0");

        if (MaxColors is < 1 or > 256)
            errors.Add("MaxColors must be between 1 and 256");

        if (LoopCount is <= 0)
            errors.Add("LoopCount must be greater than 0");

        if (Padding < 0)
            errors.Add("Padding must be non-negative");

        if (string.IsNullOrWhiteSpace(Shell))
            errors.Add("Shell must be specified");

        if (!string.IsNullOrWhiteSpace(WorkingDirectory) && !Directory.Exists(WorkingDirectory))
            errors.Add($"WorkingDirectory does not exist: {WorkingDirectory}");

        if (string.IsNullOrWhiteSpace(FontFamily))
            errors.Add("FontFamily must be specified");

        if (TypingSpeed < TimeSpan.Zero)
            errors.Add("TypingSpeed must be non-negative");

        if (WaitTimeout <= TimeSpan.Zero)
            errors.Add("WaitTimeout must be greater than 0");

        if (EndBuffer < TimeSpan.Zero)
            errors.Add("EndBuffer must be non-negative");

        if (InactivityTimeout < TimeSpan.Zero || MaxWaitForInactivity < TimeSpan.Zero)
            errors.Add("InactivityTimeout and MaxWaitForInactivity must be non-negative");

        if (StaticOutput)
        {
            foreach (var file in OutputFiles)
            {
                var ext = Path.GetExtension(file);
                if (!ext.Equals(".svg", StringComparison.OrdinalIgnoreCase) &&
                    !ext.Equals(".png", StringComparison.OrdinalIgnoreCase))
                {
                    errors.Add($"Mode static (StaticOutput) requires .svg or .png output files; got '{file}'");
                }
            }
        }

        return errors;
    }

    /// <summary>
    /// Creates SessionOptions from a list of parsed commands.
    /// Extracts Set, Output, and Env commands to build the configuration.
    /// </summary>
    public static SessionOptions FromCommands(List<ICommand> commands)
    {
        var options = new SessionOptions();

        foreach (var command in commands)
        {
            switch (command)
            {
                case SetCommand set:
                    try
                    {
                        ApplySetting(options, set.SettingName, set.Value);
                    }
                    catch (Exception ex) when (ex is FormatException or InvalidCastException or OverflowException)
                    {
                        // A value of the wrong shape (`Set Cols wide`, `Set Framerate fast`) used to surface
                        // as a bare .NET conversion message with no hint of which setting was at fault.
                        throw new TapeParseException(
                            $"Invalid value '{set.Value}' for setting '{set.SettingName}'", ex, set.LineNumber, 1);
                    }
                    break;

                case OutputCommand output:
                    options.OutputFiles.Add(output.FilePath);
                    break;

                case EnvCommand env:
                    options.Environment[env.Key] = env.Value;
                    break;
            }
        }

        return options;
    }

    /// <summary>
    /// Resolves the SMIL repeatCount value for animated SVG output.
    /// "indefinite" for an infinite loop (default), "1" for play-once-and-hold,
    /// or the explicit LoopCount.
    /// </summary>
    public string ResolveSvgRepeatCount()
    {
        if (LoopCount is { } count)
            return count.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return Loop ? "indefinite" : "1";
    }

    /// <summary>
    /// Resolves the FFmpeg gif <c>-loop</c> argument: 0 = loop forever (default),
    /// -1 = play once (no loop), N-1 = play N times. Mirrors <see cref="ResolveSvgRepeatCount"/>
    /// so Set Loop / Set LoopCount affect GIF and SVG consistently.
    /// </summary>
    public int ResolveGifLoopArgument()
    {
        if (LoopCount is { } count)
            return count <= 1 ? -1 : count - 1;
        return Loop ? 0 : -1;
    }

    /// <summary>
    /// Converts a duration setting value. The tape parser hands durations over as a
    /// <see cref="TimeSpan"/> (presets) or its invariant string form (<c>00:00:02</c>); a bare number
    /// arrives as a numeric string, and <c>--set</c> / quoted preset values may carry a unit suffix.
    /// A bare number is seconds, matching <c>Sleep 2</c> and <c>Wait@2</c> — it used to fall through to
    /// <see cref="TimeSpan.Parse(string)"/>, which reads <c>5</c> as five days.
    /// </summary>
    public static TimeSpan ToDuration(object value, bool bareNumberIsMilliseconds = false)
    {
        if (value is TimeSpan ts)
            return ts;

        var text = (value.ToString() ?? string.Empty).Trim();
        const NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        var inv = CultureInfo.InvariantCulture;

        if (double.TryParse(text, style, inv, out var bare))
            return bareNumberIsMilliseconds ? TimeSpan.FromMilliseconds(bare) : TimeSpan.FromSeconds(bare);

        if (text.EndsWith("ms", StringComparison.OrdinalIgnoreCase) && double.TryParse(text[..^2], style, inv, out var ms))
            return TimeSpan.FromMilliseconds(ms);
        if (text.EndsWith("s", StringComparison.OrdinalIgnoreCase) && double.TryParse(text[..^1], style, inv, out var sec))
            return TimeSpan.FromSeconds(sec);
        if (text.EndsWith("m", StringComparison.OrdinalIgnoreCase) && double.TryParse(text[..^1], style, inv, out var min))
            return TimeSpan.FromMinutes(min);

        return TimeSpan.Parse(text, inv);
    }

    /// <summary>
    /// Applies a setting value to the options object.
    /// </summary>
    private static void ApplySetting(SessionOptions options, string name, object value)
    {
        switch (name.ToLowerInvariant())
        {
            // Terminal dimensions
            case "cols":
                options.Cols = Convert.ToInt32(value);
                break;
            case "rows":
                options.Rows = Convert.ToInt32(value);
                break;
            case "fittocontent":
                options.FitToContent = Convert.ToBoolean(value);
                break;

            // Font settings
            case "fontsize":
                options.FontSize = Convert.ToInt32(value);
                break;
            case "fontfamily":
                options.FontFamily = value.ToString() ?? "monospace";
                break;
            case "letterspacing":
                options.LetterSpacing = Convert.ToSingle(value);
                break;
            case "lineheight":
                options.LineHeight = Convert.ToSingle(value);
                break;

            // Video settings
            case "framerate":
                options.Framerate = Convert.ToInt32(value);
                break;
            case "playbackspeed":
                options.PlaybackSpeed = Convert.ToSingle(value);
                break;
            case "loopoffset":
                options.LoopOffset = Convert.ToSingle(value);
                break;
            case "loop":
                options.Loop = Convert.ToBoolean(value);
                break;
            case "loopcount":
                options.LoopCount = Convert.ToInt32(value);
                break;
            case "maxcolors":
                options.MaxColors = Convert.ToInt32(value);
                break;

            // Styling
            case "theme":
                var themeName = value.ToString() ?? "Default";
                options.Theme = BuiltinThemes.GetByName(themeName) ?? BuiltinThemes.Default;
                break;
            case "padding":
                options.Padding = Convert.ToInt32(value);
                break;
            case "cursorblink":
                options.CursorBlink = Convert.ToBoolean(value);
                break;
            case "disablecursor":
                options.DisableCursor = Convert.ToBoolean(value);
                break;
            case "transparentbackground":
                options.TransparentBackground = Convert.ToBoolean(value);
                break;
            case "svgintrinsicsize":
                options.SvgIntrinsicSize = Convert.ToBoolean(value);
                break;
            case "svgmetadata":
                options.SvgMetadata = Convert.ToBoolean(value);
                break;

            // Behavior
            case "shell":
                options.Shell = value.ToString() ?? "bash";
                break;
            case "workingdirectory":
                options.WorkingDirectory = value.ToString();
                break;
            case "typingspeed":
                // A bare number is milliseconds here (the natural unit for a per-key delay).
                options.TypingSpeed = ToDuration(value, bareNumberIsMilliseconds: true);
                break;
            case "waittimeout":
                options.WaitTimeout = ToDuration(value);
                break;
            case "inactivitytimeout":
                options.InactivityTimeout = ToDuration(value);
                break;
            case "maxwaitforinactivity":
                options.MaxWaitForInactivity = ToDuration(value);
                break;
            case "startwaittimeout":
                options.StartWaitTimeout = ToDuration(value);
                break;
            case "startbuffer":
                options.StartBuffer = ToDuration(value);
                break;
            case "endbuffer":
            case "holdduration": // forward name for EndBuffer
                options.EndBuffer = ToDuration(value);
                break;
            case "startupdelay":
                options.StartupDelay = ToDuration(value);
                break;
            case "screenshotwaitforinactivity":
                options.ScreenshotWaitForInactivity = Convert.ToBoolean(value);
                break;
            case "screenshotinactivitytimeout":
                options.ScreenshotInactivityTimeout = ToDuration(value);
                break;
            case "staticoutput":
                options.StaticOutput = Convert.ToBoolean(value);
                break;
            case "mode": // capture mode: "animated" (default, capture frames) or "static" (one settled frame)
                options.StaticOutput = string.Equals(value.ToString(), "static", StringComparison.OrdinalIgnoreCase);
                break;
            case "size": // canvas sizing: "grid" (viewport), "fit" (crop to content), "fit-height" (keep Cols width, crop height)
            {
                var size = (value.ToString() ?? string.Empty).Replace("-", string.Empty).Replace("_", string.Empty).Trim();
                options.FitHeightOnly = size.Equals("fitheight", StringComparison.OrdinalIgnoreCase)
                    || size.Equals("fitrows", StringComparison.OrdinalIgnoreCase);
                options.FitToContent = size.StartsWith("fit", StringComparison.OrdinalIgnoreCase);
                break;
            }
        }
    }

    /// <summary>
    /// Gets the default shell for the current platform.
    /// On Windows: tries pwsh, then powershell, then cmd.
    /// On Unix/Mac: returns bash.
    /// </summary>
    private static string GetPlatformDefaultShell()
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
        {
            // Try PowerShell Core first, fallback to Windows PowerShell, then CMD
            if (IsCommandAvailable("pwsh"))
                return "pwsh";
            if (IsCommandAvailable("powershell"))
                return "powershell";
            return "cmd";
        }

        // Unix-like systems (Linux, macOS)
        return "bash";
    }

    /// <summary>
    /// Checks if a command is available in the system PATH.
    /// </summary>
    private static bool IsCommandAvailable(string command)
    {
        try
        {
            var startInfo = new System.Diagnostics.ProcessStartInfo
            {
                FileName = RuntimeInformation.IsOSPlatform(OSPlatform.Windows) ? "where" : "which",
                Arguments = command,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = System.Diagnostics.Process.Start(startInfo);
            if (process == null) return false;

            process.WaitForExit();
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }
}
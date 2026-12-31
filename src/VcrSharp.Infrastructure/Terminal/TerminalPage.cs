using System.Diagnostics;
using System.Text;
using System.Text.RegularExpressions;
using VcrSharp.Core.Rendering;
using VcrSharp.Core.Session;
using VcrSharp.Terminal;

namespace VcrSharp.Infrastructure.Terminal;

/// <summary>
/// <see cref="ITerminalPage"/> backed by an in-process PTY (ConPTY/Unix) + <see cref="VtScreen"/>.
/// Tape commands (Type/Key/Modifier/Wait/Hide/Show) run against this surface: input is written to the
/// pseudo-terminal's stdin and the real shell echoes it back through the parser; reads come from the live
/// cell grid. <paramref name="gate"/> is the lock shared with the drain thread so a snapshot never tears
/// against an in-flight <c>Feed</c>.
/// </summary>
public sealed class TerminalPage(IPtyProcess pty, VtScreen screen, Lock gate, SessionOptions options)
    : ITerminalPage
{
    private string _clipboard = string.Empty;
    private bool _cursorHidden;

    // A small pause after each key so a TUI redraws (and the drain captures the new frame) before the
    // next key — writing to the PTY is instant, so rapid key bursts (e.g. four Downs with no Sleep)
    // would otherwise collapse into one captured frame.
    private const int KeyPaceMs = 24;

    public Task TypeAsync(string text, int delayMs) => TypeAsync(text, delayMs, CancellationToken.None);

    private async Task TypeAsync(string text, int delayMs, CancellationToken cancellationToken)
    {
        foreach (var rune in text.EnumerateRunes())
        {
            Write(rune.ToString());
            if (delayMs > 0) await Task.Delay(delayMs, cancellationToken);
        }
    }

    public async Task PressKeyAsync(string key)
    {
        Write(KeyMap.ForKey(key));
        await Task.Delay(KeyPaceMs);
    }

    public async Task PressKeyCombinationAsync(List<string> modifiers, string key, CancellationToken cancellationToken)
    {
        Write(KeyMap.ForCombination(modifiers, key));
        await Task.Delay(KeyPaceMs, cancellationToken);
    }

    // Scrollback position when the previous Wait finished. `Wait+Buffer` searches the rows that
    // scrolled off since then plus the visible screen, so fast output that has already left the
    // screen is not missed.
    private long _waitMark;

    /// <summary>
    /// <c>Wait+Screen</c> (<paramref name="scope"/> "screen") searches the visible grid;
    /// <c>Wait+Line</c> ("line") searches only the row the cursor is on.
    /// </summary>
    public async Task<bool> WaitForPatternAsync(Regex pattern, string scope, int timeoutMs, CancellationToken cancellationToken)
    {
        var lineOnly = string.Equals(scope, "line", StringComparison.OrdinalIgnoreCase);
        string Text() => lineOnly ? CursorLineText() : ScreenText();
        try
        {
            return await WaitForAsync(pattern, Text, timeoutMs, cancellationToken);
        }
        finally
        {
            MarkWaitFinished();
        }
    }

    /// <summary>
    /// <c>Wait+Buffer</c> (the default scope): searches everything that scrolled off the top of the
    /// screen since the previous Wait, followed by the visible screen. The returned strings are the
    /// text that was searched; the mark itself is kept here, on the page.
    /// </summary>
    public async Task<(bool Matched, string UpdatedPersistentBuffer, string UpdatedLastSnapshot)>
        WaitForPatternInPersistentBufferAsync(Regex pattern, string persistentBuffer, string lastSnapshot,
            int timeout = 15000, CancellationToken cancellationToken = default)
    {
        try
        {
            var matched = await WaitForAsync(pattern, BufferText, timeout, cancellationToken);
            var text = BufferText();
            return (matched, text, text);
        }
        finally
        {
            MarkWaitFinished();
        }
    }

    private async Task<bool> WaitForAsync(Regex pattern, Func<string> text, int timeoutMs, CancellationToken cancellationToken)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            if (pattern.IsMatch(text())) return true;
            // The child is gone, so nothing more can arrive: let the tail flush, then report whether
            // the pattern is actually there. (WaitCommand decides what an exit means for a bare Wait.)
            if (pty.HasExited) { await SettleAfterExitAsync(cancellationToken); return pattern.IsMatch(text()); }
            await Task.Delay(25, cancellationToken);
        }
        return pattern.IsMatch(text());
    }

    private void MarkWaitFinished()
    {
        lock (gate) _waitMark = screen.ScrollbackPushedCount;
    }

    public bool HasExited => pty.HasExited;

    /// <summary>
    /// A bare <c>Wait</c> defaults to the shell-prompt pattern — fine for an interactive session, but a
    /// non-interactive <c>Exec</c> shell <em>exits</em> instead of re-prompting, so that prompt never
    /// comes. Rather than block to the timeout, once the child has exited we stop waiting: briefly let the
    /// drain flush the command's tail so the next <c>Screenshot</c>/frame sees the full output, then return.
    /// A bare <c>Wait</c> counts that as satisfied (the command is genuinely done); a <c>Wait /pattern/</c>
    /// is satisfied only if the pattern is on screen. Inert for interactive
    /// tapes, where the shell stays alive and prompt-matching works as before. Same on Windows and Unix.
    /// </summary>
    private async Task SettleAfterExitAsync(CancellationToken cancellationToken)
    {
        var last = ScreenText();
        var stableSince = Stopwatch.StartNew();
        var overall = Stopwatch.StartNew();
        while (overall.ElapsedMilliseconds < 1000)
        {
            await Task.Delay(20, cancellationToken);
            var now = ScreenText();
            if (now != last) { last = now; stableSince.Restart(); }
            else if (stableSince.ElapsedMilliseconds >= 150) return;
        }
    }

    public Task CopyToClipboardAsync(string text, CancellationToken cancellationToken)
    {
        _clipboard = text;
        return Task.CompletedTask;
    }

    public Task PasteFromClipboardAsync(CancellationToken cancellationToken)
    {
        Write(_clipboard);
        return Task.CompletedTask;
    }

    public Task<TerminalContent> GetTerminalContentWithStylesAsync() => Task.FromResult(Snapshot());

    public Task HideCursorAsync()
    {
        _cursorHidden = true;
        return Task.CompletedTask;
    }

    public async Task WaitForBufferContentAsync(int timeout = 1000)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeout)
        {
            if (ScreenText().Length > 0) return;
            await Task.Delay(20);
        }
    }

    /// <summary>Snapshot honoring the hidden-cursor / DisableCursor state.</summary>
    public TerminalContent Snapshot()
    {
        TerminalContent content;
        lock (gate) content = screen.ToTerminalContent();
        if (_cursorHidden || options.DisableCursor) content.CursorVisible = false;
        return content;
    }

    private static string RowText(TerminalCell[] row)
    {
        var line = new StringBuilder();
        foreach (var cell in row)
            if (cell.Character.Length > 0) line.Append(cell.Character);
        return line.ToString().TrimEnd();
    }

    private static string ScreenText(TerminalContent content)
    {
        var sb = new StringBuilder();
        foreach (var row in content.Cells)
            sb.Append(RowText(row)).Append('\n');
        return sb.ToString();
    }

    private string ScreenText() => ScreenText(Snapshot());

    /// <summary>The row the cursor is on, right-trimmed (no trailing newline).</summary>
    private string CursorLineText()
    {
        var content = Snapshot();
        var row = Math.Clamp(content.CursorY, 0, Math.Max(0, content.Cells.Length - 1));
        return content.Cells.Length == 0 ? string.Empty : RowText(content.Cells[row]);
    }

    /// <summary>Rows scrolled off since the previous Wait, then the visible screen.</summary>
    private string BufferText()
    {
        IReadOnlyList<string> scrolled;
        TerminalContent content;
        lock (gate)
        {
            scrolled = screen.ScrollbackTextSince(_waitMark);
            content = screen.ToTerminalContent();
        }

        if (scrolled.Count == 0) return ScreenText(content);

        var sb = new StringBuilder();
        foreach (var line in scrolled) sb.Append(line).Append('\n');
        sb.Append(ScreenText(content));
        return sb.ToString();
    }

    private void Write(string s)
    {
        if (string.IsNullOrEmpty(s)) return;
        var bytes = Encoding.UTF8.GetBytes(s);
        pty.Input.Write(bytes, 0, bytes.Length);
        pty.Input.Flush();
    }
}

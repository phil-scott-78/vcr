using System.Text.RegularExpressions;
using Shouldly;
using VcrSharp.Core.Parsing.Ast;
using VcrSharp.Core.Session;
using VcrSharp.Infrastructure.Terminal;
using VcrSharp.Terminal;
using ExecutionContext = VcrSharp.Core.Parsing.Ast.ExecutionContext;

namespace VcrSharp.Core.Tests.Infrastructure;

/// <summary>
/// <c>Wait+Screen</c>, <c>Wait+Line</c> and <c>Wait+Buffer</c> search different text, and a pattern
/// Wait fails when the process exits without the pattern appearing.
/// </summary>
public sealed class WaitScopeTests
{
    private sealed class FakePty : IPtyProcess
    {
        public Stream Output { get; } = new MemoryStream();
        public Stream Input { get; } = new MemoryStream();
        public bool HasExited { get; set; }
        public void Resize(int cols, int rows) { }
        public bool WaitForExit(int timeoutMs) => HasExited;
        public void CloseChild() { }
        public void Dispose() { }
    }

    private static (TerminalPage Page, VtScreen Screen, FakePty Pty, ExecutionContext Context) Create(int cols = 20, int rows = 3)
    {
        var pty = new FakePty();
        var screen = new VtScreen(cols, rows);
        var options = new SessionOptions();
        var page = new TerminalPage(pty, screen, new Lock(), options);
        var state = new SessionState();
        var context = new ExecutionContext(options, state, page, new FrameCapture(page, options, state));
        return (page, screen, pty, context);
    }

    private static Task Wait(ExecutionContext context, WaitScope scope, string pattern) =>
        new WaitCommand(scope, TimeSpan.FromMilliseconds(150), new Regex(pattern)).ExecuteAsync(context, TestContext.Current.CancellationToken);

    [Fact]
    public async Task Screen_FindsTextAnywhereOnTheVisibleGrid()
    {
        var (_, screen, _, context) = Create();
        screen.Feed("ready\r\nmore\r\n> ");

        await Wait(context, WaitScope.Screen, "ready");
    }

    [Fact]
    public async Task Line_SearchesOnlyTheCursorRow()
    {
        var (_, screen, _, context) = Create();
        screen.Feed("ready\r\nmore\r\n> ");

        await Wait(context, WaitScope.Line, @"^>$");                                  // the cursor row is "> "
        await Should.ThrowAsync<TimeoutException>(() => Wait(context, WaitScope.Line, "ready")); // on screen, other row
    }

    [Fact]
    public async Task Buffer_FindsTextThatAlreadyScrolledOff_ScreenDoesNot()
    {
        var (_, screen, _, context) = Create(rows: 3);
        screen.Feed("BUILD OK\r\na\r\nb\r\nc\r\nd"); // "BUILD OK" has scrolled off a 3-row screen

        await Should.ThrowAsync<TimeoutException>(() => Wait(context, WaitScope.Screen, "BUILD OK"));

        // A fresh page: the Screen wait above already moved the mark past the scrolled rows.
        var (_, screen2, _, context2) = Create(rows: 3);
        screen2.Feed("BUILD OK\r\na\r\nb\r\nc\r\nd");
        await Wait(context2, WaitScope.Buffer, "BUILD OK");
    }

    [Fact]
    public async Task Buffer_OnlyCoversScrollbackSinceThePreviousWait()
    {
        var (_, screen, _, context) = Create(rows: 2);
        screen.Feed("first\r\na\r\nb");               // "first" scrolled off
        await Wait(context, WaitScope.Buffer, "first");

        screen.Feed("\r\nc\r\nd");                     // more scrolling, but "first" predates the last Wait
        await Should.ThrowAsync<TimeoutException>(() => Wait(context, WaitScope.Buffer, "first"));
    }

    [Fact]
    public async Task PatternWait_FailsWhenTheProcessExitsWithoutThePattern()
    {
        var (_, screen, pty, context) = Create();
        screen.Feed("error: build failed");
        pty.HasExited = true;

        var ex = await Should.ThrowAsync<InvalidOperationException>(() => Wait(context, WaitScope.Buffer, "Build succeeded"));
        ex.Message.ShouldContain("exited before pattern");
    }

    [Fact]
    public async Task PatternWait_SucceedsWhenTheProcessExitedAndThePatternIsThere()
    {
        var (_, screen, pty, context) = Create();
        screen.Feed("Build succeeded");
        pty.HasExited = true;

        await Wait(context, WaitScope.Buffer, "Build succeeded");
    }

    [Fact]
    public async Task BareWait_IsSatisfiedByProcessExit()
    {
        var (_, screen, pty, context) = Create();
        screen.Feed("output with no prompt");
        pty.HasExited = true;

        await new WaitCommand(WaitScope.Buffer, TimeSpan.FromMilliseconds(150)).ExecuteAsync(context, TestContext.Current.CancellationToken);
    }
}

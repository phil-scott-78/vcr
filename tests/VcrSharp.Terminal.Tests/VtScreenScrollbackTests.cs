using Shouldly;

namespace VcrSharp.Terminal.Tests;

/// <summary>
/// The scrollback accessors that back <c>Wait+Buffer</c>: text that scrolled off the top since a mark.
/// </summary>
public sealed class VtScreenScrollbackTests
{
    [Fact]
    public void RowsThatScrollOff_AreReturnedSinceTheMark()
    {
        var screen = new VtScreen(20, 3);
        screen.ScrollbackPushedCount.ShouldBe(0);

        screen.Feed("one\r\ntwo\r\nthree\r\nfour\r\nfive");

        // 5 lines into a 3-row screen: "one" and "two" scrolled off.
        screen.ScrollbackPushedCount.ShouldBe(2);
        screen.ScrollbackTextSince(0).ShouldBe(["one", "two"]);
        screen.ScrollbackTextSince(1).ShouldBe(["two"]);
        screen.ScrollbackTextSince(2).ShouldBeEmpty();
    }

    [Fact]
    public void Mark_SeparatesOldScrollbackFromNew()
    {
        var screen = new VtScreen(20, 2);
        screen.Feed("a\r\nb\r\nc");
        var mark = screen.ScrollbackPushedCount;

        screen.Feed("\r\nd\r\ne");

        screen.ScrollbackTextSince(mark).ShouldBe(["b", "c"]);
    }

    [Fact]
    public void RingTrim_KeepsTheCountMonotonic_AndReturnsOnlyRetainedRows()
    {
        var screen = new VtScreen(10, 2);
        for (var i = 0; i < 1500; i++) screen.Feed($"l{i}\r\n");

        screen.ScrollbackPushedCount.ShouldBeGreaterThan(1000);
        var all = screen.ScrollbackTextSince(0);
        all.Count.ShouldBe(1000);                 // the ring is bounded
        all[^1].ShouldBe("l1498");                // newest retained row
        screen.ScrollbackTextSince(screen.ScrollbackPushedCount - 1).ShouldBe(["l1498"]);
    }

    [Fact]
    public void ClearingScrollback_DoesNotRewindTheCount()
    {
        var screen = new VtScreen(10, 2);
        screen.Feed("a\r\nb\r\nc\r\nd");
        var before = screen.ScrollbackPushedCount;

        screen.Feed("\u001b[3J"); // ED 3: erase screen + scrollback

        screen.ScrollbackPushedCount.ShouldBe(before);
        screen.ScrollbackTextSince(0).ShouldBeEmpty();
    }
}

using Shouldly;
using VcrSharp.Core.Parsing;
using VcrSharp.Core.Session;
using VcrSharp.Core.Settings;
using VcrSharp.Infrastructure.Session;

namespace VcrSharp.Core.Tests.Infrastructure;

/// <summary>
/// EndBuffer decides how long the final frame holds; the settings that no engine code reads warn.
/// </summary>
public sealed class RecordingTimingTests
{
    [Fact]
    public void Total_IsEndBufferPastTheLastScreenChange()
    {
        // Output kept arriving during the settle (an Exec tape): the last change is the later moment.
        RecordingSession.ComputeTotalSeconds(lastFrameSeconds: 4.0, loopEndSeconds: 0.1, TimeSpan.FromSeconds(1))
            .ShouldBe(5.0);
    }

    [Fact]
    public void Total_IncludesATrailingSleep()
    {
        // The tape ended with a Sleep after the last change: the Sleep is part of the recording.
        RecordingSession.ComputeTotalSeconds(lastFrameSeconds: 2.0, loopEndSeconds: 5.0, TimeSpan.FromSeconds(1))
            .ShouldBe(6.0);
    }

    [Fact]
    public void Total_NegativeEndBuffer_IsTreatedAsZero()
    {
        RecordingSession.ComputeTotalSeconds(3.0, 1.0, TimeSpan.FromSeconds(-2)).ShouldBe(3.0);
    }

    [Fact]
    public void EndBuffer_DefaultsToOneSecond_AndHoldDurationIsAnAlias()
    {
        new SessionOptions().EndBuffer.ShouldBe(TimeSpan.FromSeconds(1));

        var parser = new TapeParser();
        SessionOptions.FromCommands(parser.ParseTape("Set EndBuffer 2s")).EndBuffer.ShouldBe(TimeSpan.FromSeconds(2));
        SessionOptions.FromCommands(parser.ParseTape("Set HoldDuration 500ms")).EndBuffer.ShouldBe(TimeSpan.FromMilliseconds(500));
    }

    [Theory]
    [InlineData("StartupDelay 1s")]
    [InlineData("StartWaitTimeout 5s")]
    [InlineData("StartBuffer 500ms")]
    [InlineData("LoopOffset 2")]
    [InlineData("LetterSpacing 1.5")]
    [InlineData("LineHeight 1.2")]
    public void SettingsWithNoEffect_StillParse_ButWarn(string setting)
    {
        var commands = new TapeParser().ParseTape($"Set {setting}\nType \"x\"");

        var warnings = SettingDeprecations.Collect(commands);

        warnings.Count.ShouldBe(1);
        warnings[0].ShouldContain("has no effect");
    }

    [Fact]
    public void EndBuffer_IsNotDeprecated()
    {
        SettingDeprecations.Collect(new TapeParser().ParseTape("Set EndBuffer 2s\nSet HoldDuration 2s\nType \"x\""))
            .ShouldBeEmpty();
    }
}

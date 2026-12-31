using Shouldly;
using VcrSharp.Core.Parsing;
using VcrSharp.Core.Parsing.Ast;
using VcrSharp.Core.Session;

namespace VcrSharp.Core.Tests.Parsing.TapeParserTests;

/// <summary>
/// Regressions for grammar gaps found while auditing the docs against the parser: inputs the docs
/// (reasonably) showed as valid that the tokenizer or parser rejected or misread.
/// </summary>
public class GrammarRegressionTests
{
    private static readonly TapeParser Parser = new();

    [Theory]
    [InlineData("Set WaitTimeout 2m", 120)]
    [InlineData("Set WaitTimeout 1.5m", 90)]
    [InlineData("Set WaitTimeout 500ms", 0.5)]
    [InlineData("Set WaitTimeout 30s", 30)]
    public void Set_DurationWithUnit_IncludingMinutes(string source, double seconds)
    {
        SessionOptions.FromCommands(Parser.ParseTape(source)).WaitTimeout.ShouldBe(TimeSpan.FromSeconds(seconds));
    }

    [Theory]
    [InlineData("Set WaitTimeout 5", 5)]
    [InlineData("Set InactivityTimeout 1.5", 1.5)]
    [InlineData("Set WaitTimeout \"45s\"", 45)]
    public void Set_BareNumberDuration_IsSeconds_NotDays(string source, double seconds)
    {
        var options = SessionOptions.FromCommands(Parser.ParseTape(source));
        var actual = source.Contains("Inactivity") ? options.InactivityTimeout : options.WaitTimeout;
        actual.ShouldBe(TimeSpan.FromSeconds(seconds));
    }

    [Fact]
    public void Set_TypingSpeed_BareNumber_IsMilliseconds()
    {
        SessionOptions.FromCommands(Parser.ParseTape("Set TypingSpeed 80")).TypingSpeed
            .ShouldBe(TimeSpan.FromMilliseconds(80));
    }

    [Fact]
    public void LeadingDotDecimal_Parses()
    {
        var commands = Parser.ParseTape("Sleep .5\nDown@.5 2\nType@.25 \"x\"");

        commands[0].ShouldBeOfType<SleepCommand>().Duration.ShouldBe(TimeSpan.FromMilliseconds(500));
        var down = commands[1].ShouldBeOfType<KeyCommand>();
        down.Speed.ShouldBe(TimeSpan.FromMilliseconds(500));
        down.RepeatCount.ShouldBe(2);
        commands[2].ShouldBeOfType<TypeCommand>().Speed.ShouldBe(TimeSpan.FromMilliseconds(250));
    }

    [Fact]
    public void BareSleep_FollowedByKeyOnNextLine_IsTwoCommands()
    {
        var commands = Parser.ParseTape("Sleep 1\nEnter\nSleep 2\nTab");

        commands.Count.ShouldBe(4);
        commands[0].ShouldBeOfType<SleepCommand>().Duration.ShouldBe(TimeSpan.FromSeconds(1));
        commands[1].ShouldBeOfType<KeyCommand>().KeyName.ShouldBe("Enter");
        commands[3].ShouldBeOfType<KeyCommand>().KeyName.ShouldBe("Tab");
    }

    [Fact]
    public void Sleep_WithSpacedUnit_StillParses()
    {
        Parser.ParseTape("Sleep 2 s")[0].ShouldBeOfType<SleepCommand>().Duration.ShouldBe(TimeSpan.FromSeconds(2));
    }

    [Fact]
    public void NoArgMacroExec_DoesNotSwallowNextLine()
    {
        var commands = Parser.ParseTape("Exec showcase\nEnter");

        commands.Count.ShouldBe(2);
        var exec = commands[0].ShouldBeOfType<ExecCommand>();
        exec.MacroArg.ShouldBeNull();
        commands[1].ShouldBeOfType<KeyCommand>().KeyName.ShouldBe("Enter");
    }

    [Fact]
    public void MacroExec_ArgumentOnSameLine_StillBinds()
    {
        Parser.ParseTape("Exec showcase table")[0].ShouldBeOfType<ExecCommand>().MacroArg.ShouldBe("table");
        Parser.ParseTape("Exec showcase \"emit --lines 20\"")[0].ShouldBeOfType<ExecCommand>().MacroArg
            .ShouldBe("emit --lines 20");
    }

    [Theory]
    [InlineData("Output Altitude.svg", "Altitude.svg")]
    [InlineData("Output Shifted.svg", "Shifted.svg")]
    [InlineData("Output Ctrlz.svg", "Ctrlz.svg")]
    [InlineData("Output truecolor.svg", "truecolor.svg")]
    [InlineData("Output falsework.svg", "falsework.svg")]
    [InlineData("Output my-demo.svg", "my-demo.svg")]
    [InlineData("Output assets/version-badge.svg", "assets/version-badge.svg")]
    public void BareWordPaths_ThatLookLikeKeywordsOrContainHyphens_Parse(string source, string path)
    {
        Parser.ParseTape(source)[0].ShouldBeOfType<OutputCommand>().FilePath.ShouldBe(path);
    }

    [Fact]
    public void Set_Size_FitHeight_Unquoted()
    {
        var options = SessionOptions.FromCommands(Parser.ParseTape("Set Size fit-height"));
        options.FitToContent.ShouldBeTrue();
        options.FitHeightOnly.ShouldBeTrue();
    }

    [Fact]
    public void ModifierChords_AndBooleans_StillParse()
    {
        var commands = Parser.ParseTape("Set Loop false\nSet DisableCursor TRUE\nCtrl+C\nAlt+Enter\nCtrl+Shift+Tab");

        commands[0].ShouldBeOfType<SetCommand>().Value.ShouldBe("False");
        commands[1].ShouldBeOfType<SetCommand>().Value.ShouldBe("True");
        commands[2].ShouldBeOfType<ModifierCommand>();
        commands[3].ShouldBeOfType<ModifierCommand>();
        commands[4].ShouldBeOfType<ModifierCommand>();
    }

    [Fact]
    public void WaitPattern_EscapedSlash_IsPartOfThePattern()
    {
        var wait = Parser.ParseTape(@"Wait /a\/b/")[0].ShouldBeOfType<WaitCommand>();
        wait.Pattern!.IsMatch("a/b").ShouldBeTrue();
        wait.Pattern.IsMatch("ab").ShouldBeFalse();
    }

    [Fact]
    public void WaitPattern_Empty_IsAParseError()
    {
        Should.Throw<TapeParseException>(() => Parser.ParseTape("Wait //"));
    }

    [Fact]
    public void Set_ValueOfTheWrongShape_NamesTheSetting()
    {
        var ex = Should.Throw<TapeParseException>(() =>
            SessionOptions.FromCommands(Parser.ParseTape("Set Theme \"Dracula\"\nSet Cols wide")));
        ex.Message.ShouldContain("Cols");
        ex.Message.ShouldContain("wide");
        ex.Line.ShouldBe(2);
    }

    [Theory]
    [InlineData("Set Framerate 500", "Framerate must be between 1 and 120")]
    [InlineData("Set MaxColors 0", "MaxColors must be between 1 and 256")]
    [InlineData("Set Padding -5", "Padding must be non-negative")]
    [InlineData("Set Cols 0", "Cols must be between 1 and 10000")]
    [InlineData("Set Rows 20000", "Rows must be between 1 and 10000")]
    public void Validate_ReportsOutOfRangeSettings(string source, string expected)
    {
        SessionOptions.FromCommands(Parser.ParseTape(source)).Validate().ShouldContain(expected);
    }

    [Fact]
    public void Validate_DoesNotRequireAnOutput()
    {
        // A tape may produce only Screenshot files (that is how `vcr snap` works), so a missing Output
        // is not an error.
        SessionOptions.FromCommands(Parser.ParseTape("Type \"x\"\nScreenshot \"s.svg\"")).Validate().ShouldBeEmpty();
    }
}

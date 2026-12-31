using Superpower;
using Superpower.Model;
using Superpower.Parsers;
using Superpower.Tokenizers;

namespace VcrSharp.Core.Parsing;

/// <summary>
/// Tokenizer for tape files.
/// </summary>
public static class TapeTokenizer
{
    /// <summary>
    /// Matches a command keyword only when it is NOT immediately followed by an identifier
    /// continuation character. This lets setting names that begin with a command keyword
    /// (e.g. "WaitTimeout", "WaitPattern", "ScreenshotWaitForInactivity") tokenize as a single
    /// identifier instead of "keyword + rest". (TokenizerBuilder's requireDelimiters only guards
    /// the left boundary, not the right.)
    /// </summary>
    private static TextParser<TextSpan> Keyword(string word)
    {
        var matcher = Span.EqualTo(word);
        return input =>
        {
            var result = matcher(input);
            if (!result.HasValue)
                return result;

            var next = result.Remainder.ConsumeChar();
            if (next.HasValue && (char.IsLetterOrDigit(next.Value) || next.Value == '_'))
                return Result.Empty<TextSpan>(input);

            return result;
        };
    }

    // Escape sequence parser for double-quoted strings - returns string to preserve unknown escapes
    private static TextParser<string> EscapeSequence =>
        from backslash in Character.EqualTo('\\')
        from escaped in Character.AnyChar
        select escaped switch
        {
            'n' => "\n",
            't' => "\t",
            'r' => "\r",
            '\\' => "\\",
            '"' => "\"",
            _ => $"\\{escaped}" // Unknown escape: preserve backslash for backward compatibility
        };

    // Double-quoted string with escape support
    // Note: Newlines are explicitly excluded to prevent strings from spanning multiple lines,
    // which causes confusing error messages when quotes are left unclosed (common with Windows paths ending in \")
    private static TextParser<Unit> DoubleQuotedString =>
        from open in Character.EqualTo('"')
        from parts in EscapeSequence.Or(Character.ExceptIn('"', '\\', '\r', '\n').Select(c => c.ToString())).Many()
        from close in Character.EqualTo('"')
        select Unit.Value;

    // Single-quoted strings remain completely literal (no escape processing)
    private static TextParser<Unit> SingleQuotedString =>
        from open in Character.EqualTo('\'')
        from content in Character.Except('\'').Many()
        from close in Character.EqualTo('\'')
        select Unit.Value;

    // Backtick-quoted strings remain completely literal (no escape processing)
    private static TextParser<Unit> BacktickQuotedString =>
        from open in Character.EqualTo('`')
        from content in Character.Except('`').Many()
        from close in Character.EqualTo('`')
        select Unit.Value;

    // The numeric part shared by Number and Duration: optional '-', then either "12", "12.5" or a
    // leading-dot decimal ".5". (Numerics.Decimal rejects ".5", which made `Sleep .5` a parse error.)
    private static readonly TextParser<Unit> NumericPart =
        from negative in Character.EqualTo('-').OptionalOrDefault()
        from body in
            (from intDigits in Character.Digit.AtLeastOnce()
             from frac in Character.EqualTo('.').IgnoreThen(Character.Digit.AtLeastOnce()).Try().OptionalOrDefault()
             select Unit.Value)
            .Or(Character.EqualTo('.').IgnoreThen(Character.Digit.AtLeastOnce()).Value(Unit.Value))
        select Unit.Value;

    // Number parser (including negative and decimal)
    private static TextParser<Unit> Number => NumericPart;

    // Duration parser (number followed by unit)
    // Must match the entire pattern atomically to prevent "2m" from being split into "2" + "m".
    // "ms" is tried first and wrapped in Try() so a bare "m" (minutes) backtracks instead of failing
    // after consuming the 'm' — without it `Set WaitTimeout 2m` never tokenized as a duration. The
    // unit must also end the word, so "2much" is not read as "2m" + "uch".
    private static readonly TextParser<Unit> Duration =
        from number in NumericPart
        from unit in Span.EqualTo("ms").Try().Or(Span.EqualTo("m")).Or(Span.EqualTo("s"))
        from boundary in Parse.Not(Character.LetterOrDigit.Or(Character.EqualTo('_')))
        select Unit.Value;

    // Regex pattern parser. A backslash escapes the next character, so "\/" puts a literal slash in the
    // pattern instead of ending it. An empty pattern ("//") is rejected: it would match everything.
    private static TextParser<Unit> Regex =>
        from open in Character.EqualTo('/')
        from pattern in Character.EqualTo('\\').IgnoreThen(Character.ExceptIn('\r', '\n')).Value(Unit.Value)
            .Or(Character.ExceptIn('/', '\\', '\r', '\n').Value(Unit.Value))
            .AtLeastOnce()
        from close in Character.EqualTo('/')
        select Unit.Value;

    // Identifier parser (letter followed by letter/digit/underscore/dot/slash/hyphen for file paths
    // and bare-word values such as `Output my-demo.svg` or `Set Size fit-height`)
    private static TextParser<Unit> Identifier =>
        from first in Character.Letter
        from rest in Character.LetterOrDigit.Or(Character.In('_', '.', '/', '\\', '-')).Many()
        select Unit.Value;

    /// <summary>
    /// Matches a modifier/boolean word only when it is a whole word, so a bare word that merely starts
    /// with one (`Output Altitude.svg`, `Set Theme trueblue`, `Use Shifted`) tokenizes as an identifier.
    /// </summary>
    private static TextParser<TextSpan> WholeWord(string word, bool ignoreCase = false)
    {
        var matcher = ignoreCase ? Span.EqualToIgnoreCase(word) : Span.EqualTo(word);
        return input =>
        {
            var result = matcher(input);
            if (!result.HasValue)
                return result;

            var next = result.Remainder.ConsumeChar();
            if (next.HasValue && (char.IsLetterOrDigit(next.Value) || next.Value is '_' or '.' or '/' or '\\' or '-'))
                return Result.Empty<TextSpan>(input);

            return result;
        };
    }

    /// <summary>
    /// Creates the tokenizer for tape files.
    /// </summary>
    public static Tokenizer<TapeToken> Create()
    {
        return new TokenizerBuilder<TapeToken>()
            // Ignore comments (must come before other patterns)
            .Ignore(Character.EqualTo('#')
                .IgnoreThen(Character.ExceptIn('\n', '\r').Many())
                .Value(Unit.Value))

            // Ignore newlines (they're just command separators)
            .Ignore(Span.EqualTo("\r\n"))
            .Ignore(Character.EqualTo('\n'))
            .Ignore(Character.EqualTo('\r'))

            // Wait scopes (must come before Plus operator and keywords)
            .Match(Span.EqualTo("+Screen"), TapeToken.PlusScreen, requireDelimiters: true)
            .Match(Span.EqualTo("+Buffer"), TapeToken.PlusBuffer, requireDelimiters: true)
            .Match(Span.EqualTo("+Line"), TapeToken.PlusLine, requireDelimiters: true)

            // Keywords - Commands. Keyword() guards the RIGHT boundary (so "WaitTimeout" /
            // "ScreenshotWaitForInactivity" tokenize as identifiers) and requireDelimiters guards
            // the LEFT. Note: "Wait+Line" still works because "+" is a delimiter.
            .Match(Keyword("Set"), TapeToken.Set, requireDelimiters: true)
            .Match(Keyword("Use"), TapeToken.Use, requireDelimiters: true)
            .Match(Keyword("Run"), TapeToken.Run, requireDelimiters: true)
            .Match(Keyword("Output"), TapeToken.Output, requireDelimiters: true)
            .Match(Keyword("Type"), TapeToken.Type, requireDelimiters: true)
            .Match(Keyword("Sleep"), TapeToken.Sleep, requireDelimiters: true)
            .Match(Keyword("Hide"), TapeToken.Hide, requireDelimiters: true)
            .Match(Keyword("Show"), TapeToken.Show, requireDelimiters: true)
            .Match(Keyword("Screenshot"), TapeToken.Screenshot, requireDelimiters: true)
            .Match(Keyword("Env"), TapeToken.Env, requireDelimiters: true)
            .Match(Keyword("Exec"), TapeToken.Exec, requireDelimiters: true)
            .Match(Keyword("Wait"), TapeToken.Wait, requireDelimiters: true)

            // Keywords - Modifiers (before Identifier so "Ctrl+C" tokens work)
            // Parser will accept these as identifiers when needed (e.g., "CtrlTimeout" as identifier)
            .Match(WholeWord("Ctrl"), TapeToken.Ctrl)
            .Match(WholeWord("Alt"), TapeToken.Alt)
            .Match(WholeWord("Shift"), TapeToken.Shift)

            // Keywords - Boolean (case-insensitive, before Identifier so boolean values work)
            .Match(WholeWord("true", ignoreCase: true), TapeToken.True)
            .Match(WholeWord("false", ignoreCase: true), TapeToken.False)

            // Identifier (after commands but before special keys so "EndBuffer", "WaitTimeout" etc. are matched as identifiers)
            // Command keywords above still work because they have requireDelimiters: true
            // Modifiers and booleans above get priority but parser will accept identifiers where needed
            .Match(Identifier, TapeToken.Identifier)

            // Keywords - Special keys (after Identifier so compound words like "EndBuffer" match as Identifier first)
            .Match(Span.EqualTo("Enter"), TapeToken.Enter)
            .Match(Span.EqualTo("Space"), TapeToken.Space)
            .Match(Span.EqualTo("Tab"), TapeToken.Tab)
            .Match(Span.EqualTo("Backspace"), TapeToken.Backspace)
            .Match(Span.EqualTo("Delete"), TapeToken.Delete)
            .Match(Span.EqualTo("Insert"), TapeToken.Insert)
            .Match(Span.EqualTo("Escape"), TapeToken.Escape)
            .Match(Span.EqualTo("PageUp"), TapeToken.PageUp)
            .Match(Span.EqualTo("PageDown"), TapeToken.PageDown)
            .Match(Span.EqualTo("Home"), TapeToken.Home)
            .Match(Span.EqualTo("End"), TapeToken.End)
            .Match(Span.EqualTo("Up"), TapeToken.Up)
            .Match(Span.EqualTo("Down"), TapeToken.Down)
            .Match(Span.EqualTo("Left"), TapeToken.Left)
            .Match(Span.EqualTo("Right"), TapeToken.Right)

            // Operators
            .Match(Character.EqualTo('@'), TapeToken.At)
            .Match(Character.EqualTo('+'), TapeToken.Plus)

            // String literals (order matters - most specific first)
            .Match(DoubleQuotedString, TapeToken.String)
            .Match(SingleQuotedString, TapeToken.StringLiteral)
            .Match(BacktickQuotedString, TapeToken.StringLiteral)

            // Regex pattern
            .Match(Regex, TapeToken.Regex)

            // Duration (must come before Number to match "500ms" as Duration not Number+"ms")
            .Match(Duration, TapeToken.Duration)

            // Number
            .Match(Number, TapeToken.Number)

            // Ignore whitespace (spaces and tabs)
            .Ignore(Span.WhiteSpace)

            .Build();
    }
}

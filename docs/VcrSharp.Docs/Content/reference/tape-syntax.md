---
title: "Tape File Syntax Reference"
description: "Complete catalog of every command, lexical rule, and parser rule in the VCR# tape file format."
uid: "docs.reference.tape-syntax"
order: 4100
---

A tape file (`.tape`) is a plain-text script of commands that run in order. This page catalogs every command and the lexical and parser rules that govern a tape.

For the full list of `Set` settings (names, defaults, effect) see the [configuration options reference](xref:docs.reference.configuration-options). For the `vcr.toml` preset/macro layer used by `Use` and the `Exec` macro form, see the [vcr.toml reference](xref:docs.reference.vcr-toml). For the CLI verbs that consume tapes, see the [CLI commands reference](xref:docs.reference.cli-commands).

## Command catalog

The table below is the complete set of commands. Detailed entries follow.

| Command | Purpose |
|---------|---------|
| `Output <path>` | Declare an output target (format chosen by extension). |
| `Set <Name> <value>` | Configure a setting. Must precede all action commands. |
| `Type[@speed] "text"` | Type characters into the terminal. |
| Special keys | `Enter`, `Tab`, `Up`, etc. — single keypresses, optionally repeated. |
| Modifier chords | `Ctrl+C`, `Alt+Enter`, `Ctrl+Alt+Shift+Tab`, etc. |
| `Sleep <duration>` | Pause for a fixed duration. |
| `Wait[+Scope][@timeout] [/regex/]` | Block until the screen matches a pattern. |
| `Hide` / `Show` | Pause / resume frame capture. |
| `Screenshot <path>` | Capture one frame mid-recording (`.png` or `.svg`). |
| `Exec "command"` | Run a real shell command (literal form). |
| `Exec name arg` | Expand a `[macro]` from `vcr.toml` (macro form). |
| `Env KEY "value"` | Set an environment variable for the session. |
| `Use <preset>` | Apply a named preset from a discovered `vcr.toml`. |
| `Run "command"` | Sugar for `Type` + `Enter` + `Wait`. |

## Output

Declares a file the recording is written to. The format is chosen by the file extension (matched case-insensitively). A path with no extension is treated as a **directory of PNG frames**.

```tape
Output "demo.svg"     # animated SVG (no FFmpeg required)
Output "demo.gif"     # animated GIF (requires FFmpeg)
Output "demo.mp4"     # H.264 MP4 (requires FFmpeg)
Output "demo.webm"    # VP9 WebM (requires FFmpeg)
Output "demo.png"     # single-frame PNG
Output "frames/"      # directory of PNG frames + a frames.txt manifest
```

A tape may have multiple `Output` lines to emit several formats from one run. An `Output` with any other extension is skipped with a warning; the run still succeeds. Relative paths resolve against the directory `vcr` is run from, not the tape's directory.

The path may be quoted or a [bare word](#bare-words-and-paths). Per-format behavior is in the [output formats reference](xref:docs.reference.output-formats).

## Set

Configures a setting. The value is a quoted string, a duration, a number, a boolean, or a bare word.

```tape
Set Theme Dracula
Set Cols 100
Set FontSize 22
Set TypingSpeed 40ms
Set TransparentBackground true
Set Mode static
```

Parser rules for `Set`:

- **All `Set` commands must come before any action command.** The action commands are `Type`, special keys, modifier chords, `Sleep`, `Wait`, `Hide`, `Show`, `Screenshot`, `Exec`, and `Run`. `Output`, `Env`, and `Use` may appear anywhere.
- **No setting may be set twice.** A duplicate `Set` of the same name is a parse error.
- **An unknown setting name is a parse error**, with a "Did you mean…?" suggestion when a close match exists.

The value itself is not checked when the tape is parsed. The full catalog of setting names and what is and is not enforced lives in the [configuration options reference](xref:docs.reference.configuration-options).

## Type

Types text character-by-character.

```tape
Type "echo hello"
Type@500ms "slow typing"   # override per-character delay for this command
```

The text must be a [string literal](#string-literals). The optional `@<duration>` suffix overrides the per-character delay for that command only; the default is `Set TypingSpeed` (60ms).

## Special keys

Each special key sends one keypress. Every special key accepts an optional `@<speed>` and an optional trailing **repeat count**.

```tape
Enter
Backspace 5          # press Backspace five times
Down@100ms 3         # press Down three times, 100ms apart
```

Available keys:

| | | | |
|---|---|---|---|
| `Enter` | `Space` | `Tab` | `Backspace` |
| `Delete` | `Insert` | `Escape` | `Up` |
| `Down` | `Left` | `Right` | `PageUp` |
| `PageDown` | `Home` | `End` | |

- Key names match **case-insensitively** (`enter`, `BACKSPACE 2`).
- `@<speed>` is the delay **between repeats**; the default is `TypingSpeed`. It has no effect on a single press.
- Each keypress is followed by a fixed 24 ms pause so the program has time to redraw.
- Function keys are not standalone commands; they are available only as the final key of a [modifier chord](#modifier-chords).

## Modifier chords

A chord is one or more modifiers — `Ctrl`, `Alt`, `Shift` (exact case) — each joined with `+`, followed by a final key. Modifiers may appear in any order.

```tape
Ctrl+C
Alt+Enter
Shift+Tab
Ctrl+Right
Ctrl+F5
Ctrl+Alt+Shift+Tab
```

- The final key is `Enter`, `Tab`, `Space`, `Escape`, `Backspace`, `Delete`, or any identifier: a letter, another special-key name (`Up`, `Home`, `PageDown`, …), or `F1`–`F12`. Special-key names here must use the documented casing.
- A digit or punctuation character is **not** accepted as the final key (`Ctrl+1` is a parse error).
- A chord takes no `@speed` and no repeat count.

## Sleep

Pauses for a fixed duration. It does not look at output.

```tape
Sleep 1s
Sleep 500ms
Sleep 1.5m
```

A bare number means seconds (`Sleep 1` is one second), but prefer an explicit unit: because line breaks are not significant, a bare-number `Sleep` followed by a special-key line reads the key name as the unit and fails.

```text
Sleep 1
Enter        # error: Invalid duration unit: Enter
```

Unit rules are in the [duration parsing reference](xref:docs.reference.duration-parsing).

## Wait

Blocks until the visible screen matches a regular expression.

```tape
Wait                       # wait for the shell prompt pattern
Wait /Complete/            # wait until "Complete" appears
Wait+Line /ready/          # scope suffix (see below)
Wait+Screen /done/
Wait@10s /ready/           # override the timeout for this command
Wait+Screen@5s /Complete/  # combine scope and timeout
```

- **`/regex/`** (optional). With no pattern, `Wait` uses the shell's prompt pattern, `>\s*$` (multiline) — VCR# gives every supported shell a `> ` prompt. A bare `Wait` therefore waits for the prompt to return; it does not wait for output to settle.
- **`@<timeout>`** (optional) overrides `Set WaitTimeout` (default 15s) for this command.
- **Scope** (optional): `+Buffer` (the default), `+Line`, or `+Screen`. All three are accepted, and all three currently match against the **whole visible screen**; there is no behavioral difference between them.
- **Process exit satisfies any `Wait`.** In a tape with `Exec`, the shell runs the command and exits rather than returning to a prompt. Once that process has exited, a `Wait` (with or without a pattern) returns successfully after a brief flush.
- A `Wait` that reaches its timeout without a match fails the recording with a timeout error.
- The keyword `Wait` matches case-insensitively.

Pattern rules are under [Regex patterns](#regex-patterns).

## Hide / Show

`Hide` stops frame capture; `Show` resumes it. Commands keep executing while hidden — only capture is paused.

```tape
Hide
Type "secret setup"
Enter
Wait
Show
```

## Screenshot

Captures a single frame at the current point in the recording. The format is chosen by the file extension: `.svg` produces a vector screenshot, `.png` a raster image. Any other extension is an error. An `.svg` screenshot is cropped to content only when `Size` is a `fit` value; a `.png` screenshot is always the full grid.

```tape
Screenshot "frame.png"   # raster
Screenshot "frame.svg"   # vector (scalable, searchable text)
```

<VcrTape src="../demos/screenshot-svg.svg" />

By default the frame is captured immediately. `Set ScreenshotWaitForInactivity true` makes it wait for the screen to stop changing first.

## Exec

Runs a real shell command, capturing actual output. `Exec` has two forms.

**Literal form** — a string literal:

```tape
Exec "dotnet build"
Exec "git status"
```

The shell is launched with the command as its foreground process and exits when the command finishes; the launch line is never echoed. Later `Type`/key commands flow to the running program. Multiple `Exec` lines — wherever they appear in the tape — are joined with `; ` (` & ` under `cmd`) into that one launch command. After the last tape command, VCR# waits for the screen to stop changing (`InactivityTimeout`, capped by `MaxWaitForInactivity`, and at least 2 seconds when the tape has an `Exec`).

<VcrTape src="../demos/exec-real-command.svg" />

**Macro form** — a bare name plus an optional argument, expanding a `[macro]` template defined in `vcr.toml`:

```tape
Exec showcase MyDemo
```

The argument is a bare word or a string literal. The macro is expanded before recording. See the [vcr.toml reference](xref:docs.reference.vcr-toml) for `[macro]` templates and their `{0}` / `{name}` placeholders.

> [!CAUTION]
> Line breaks are not significant, so a macro `Exec` written **without** an argument takes the next bare word as its argument — including a special key on the following line. `Exec showcase` followed by `Enter` parses as `Exec showcase Enter`. Give the macro an explicit argument when a key or other bare word follows it.

> [!NOTE]
> Whether a tape contains any `Exec` changes the launch shape. With **no** `Exec`, VCR# launches an interactive shell and the tape types its own visible command line. With **at least one** `Exec`, the command runs as the hidden foreground process and the launch line is not echoed.

## Env

Sets an environment variable for the session. The key is a bare word; the value must be a string literal.

```tape
Env NODE_ENV "production"
Env API_KEY "secret123"
```

## Use

Applies a named preset from a discovered `vcr.toml`. The preset's settings are folded in before recording. The name is a bare word or a string literal.

```tape
Use doc
```

The tape's own `Set` lines always win over a preset. When multiple `Use` lines are present, the later one wins. See the [vcr.toml reference](xref:docs.reference.vcr-toml) for preset definitions, inheritance, and output templates.

## Run

Sugar for `Type "command"`, then `Enter`, then a bare `Wait` (which waits for the shell prompt pattern). It is expanded into those primitive commands before recording, and counts as an action command for the `Set` ordering rule.

```tape
Run "dotnet --version"
```

is equivalent to:

```tape
Type "dotnet --version"
Enter
Wait
```

## Removed and deprecated commands

These commands and settings no longer exist. Using one is a **parse error**.

| Removed | Replacement |
|---------|-------------|
| `Copy` | — |
| `Paste` | — |
| `Require` | — (the FFmpeg check is automatic) |
| `Source` | `vcr.toml` presets with `Use`. |
| `Set Width` / `Set Height` | `Set Cols` / `Set Rows`. |
| `Set WaitPattern` | A `/regex/` argument on `Wait`. |
| `Set CssVariables` | — |
| `Set Margin`, `Set MarginFill`, `Set WindowBarSize`, `Set BorderRadius` | — (`Set Padding` is the only spacing setting). |

Two older settings still parse but emit a **deprecation warning**:

| Deprecated | Successor |
|------------|-----------|
| `Set StaticOutput true` | `Set Mode static` |
| `Set FitToContent true` | `Set Size fit` |

`vcr migrate` rewrites the two deprecated booleans into `mode` / `size` preset keys.

## Lexical rules

### Lines and whitespace

Line breaks are **not significant**. The tokenizer discards newlines, so a tape is one stream of tokens: several commands may share a line, and a command's optional trailing argument can be taken from the following line. Two cases matter in practice — a bare-number [`Sleep`](#sleep) and a no-argument macro [`Exec`](#exec), each followed by a special key. Spaces and tabs separate tokens and are otherwise ignored; whitespace inside string literals is preserved.

### Comments

A `#` begins a comment that runs to the end of the line. It may start a line or follow a command. A `#` inside a string literal is part of the string.

```tape
# whole-line comment
Set Theme Dracula   # trailing comment
```

### String literals

There are three quote styles:

| Style | Example | Escapes |
|-------|---------|---------|
| Double | `"a\tb"` | `\n`, `\t`, `\r`, `\\`, `\"` are interpreted. Cannot span lines. |
| Single | `'C:\path'` | Literal — no escape processing. |
| Backtick | `` `C:\path` `` | Literal — no escape processing. |

In a double-quoted string, a backslash followed by any other character is **preserved as written** (`"\d"` stays `\d`); it is not an error. A Windows path in double quotes is therefore safe only when no segment starts with `n`, `t`, or `r` — use single or backtick quotes for paths.

```tape
Type "line one\nline two"     # \n becomes a real newline
Type 'C:\Users\demo'          # backslashes are literal
Exec `dir "C:\Program Files"` # literal, and can embed double quotes
```

### Bare words and paths

A bare (unquoted) word must **start with a letter** and may contain only letters, digits, and `_`, `.`, `/`, `\`. This applies to `Output`, `Screenshot`, and `Use` arguments, `Env` keys, macro names and arguments, and bare `Set` values.

- `Output demo.svg` and `Output frames/` are valid bare paths.
- A path containing a hyphen or space, or starting with `.` or a digit, must be quoted: `Output "my-demo.svg"`, `Output "./out/demo.svg"`.
- A bare word that begins with `Ctrl`, `Alt`, `Shift`, `true`, or `false` is split into two tokens and fails to parse; quote it.

### Numbers

Numbers are integers (`100`) or decimals (`1.5`). A decimal needs a **leading digit**: write `0.5`, not `.5`. Numbers are used for key repeat counts, numeric settings, and the numeric part of durations.

### Duration literals

A duration is a number immediately followed by `ms`, `s`, or `m` (lowercase, no space): `500ms`, `2s`, `1.5m`. The `m` suffix works in command arguments (`Sleep 2m`, `Wait@10m`) but is a **parse error in a `Set` value** — write `Set WaitTimeout 120s`, not `2m`. What a number **without** a unit means depends on where it appears; the rules are in the [duration parsing reference](xref:docs.reference.duration-parsing).

### Regex patterns

A regex is written between forward slashes and is used by `Wait`.

```tape
Wait /Complete/
Wait /\d{3} tests passed/
```

- Patterns are .NET regular expressions (`System.Text.RegularExpressions`), case-sensitive, with no options set. The text searched is the visible screen, one line per row with trailing spaces removed.
- A `/` **cannot be escaped** inside a pattern; the pattern ends at the first `/`. Match a slash with `\x2f`.
- An empty pattern (`Wait //`) parses and matches immediately.

## Parser rules

- **Ordering.** All `Set` commands must appear before any action command (`Type`, special keys, modifier chords, `Sleep`, `Wait`, `Hide`, `Show`, `Screenshot`, `Exec`, `Run`). `Output`, `Env`, and `Use` are exempt.
- **No duplicate settings.** Setting the same name more than once is a parse error.
- **Unknown settings.** An unrecognized `Set` name is a parse error.
- **Case.** Command keywords (`Set`, `Output`, `Type`, `Sleep`, `Hide`, `Show`, `Screenshot`, `Env`, `Exec`, `Use`, `Run`) and the modifiers `Ctrl`/`Alt`/`Shift` are case-sensitive. Special-key commands, `Wait`, setting names, and `true`/`false` are case-insensitive.
- **Unknown theme names are not errors** — VCR# falls back to the `Default` theme. Names match case-insensitively, but spaces matter (`"One Dark"`, not `OneDark`).

```tape
# settings first…
Set Theme Dracula
Set FontSize 24

# …then actions
Type "echo hello"
Enter
Wait
```

## See also

- [Configuration options reference](xref:docs.reference.configuration-options) — every `Set` setting.
- [Duration parsing reference](xref:docs.reference.duration-parsing) — where a bare number means seconds, milliseconds, or days.
- [vcr.toml reference](xref:docs.reference.vcr-toml) — presets for `Use` and macros for `Exec`.
- [CLI commands reference](xref:docs.reference.cli-commands) — the verbs that run tapes.

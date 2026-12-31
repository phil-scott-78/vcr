---
title: "Override Settings from the CLI"
description: "Override tape settings and append extra output targets from the command line without editing the tape."
uid: "docs.how-to.cli-overrides"
order: 2500
---

You can override tape settings and add output targets at the command line, so one tape produces many variants without edits. This is how you batch-render every theme, sweep terminal sizes, or drop in an extra format for a quick check.

Two repeatable flags do the work on the default `vcr <tape>` verb:

- `--set KEY=VALUE` overrides a setting (it replaces the tape's `Set KEY …`, with a few differences in how the value is written — see below).
- `-o`/`--output FILE` appends an extra `Output` target.

## Override a setting with --set

`--set KEY=VALUE` overrides a single setting. Repeat the flag to override several at once:

```powershell
vcr demo.tape --set Theme=Dracula
vcr demo.tape --set Theme=Monokai --set Cols=120 --set Rows=30
```

`--set` behaves differently from a tape `Set` line in four ways:

- **Case-insensitive key.** `--set theme=Nord` and `--set Theme=Nord` are the same setting. Theme names are case-insensitive too, but spacing matters: `"One Dark"` (or `"one dark"`), not `OneDark`.
- **It overrides the matching tape `Set`.** If the tape already declares `Set Theme "One Dark"`, then `--set Theme=Dracula` wins.
- **It is exempt from the once-only and ordering rules.** A tape `Set` must appear before any action command and cannot be duplicated; `--set` has neither restriction, because it is applied after the tape is parsed. (If you repeat the same key, the first `--set` wins.)
- **It is not validated.** The tape parser rejects an unknown `Set` name; `--set` does not. A misspelled key, or a removed setting such as `Width`, `Height`, `WaitPattern`, or `CssVariables`, is **silently ignored** — the recording succeeds with the setting unchanged. Check spelling if an override seems to do nothing.

> [!TIP]
> Quote any value that contains spaces. Multi-word theme names need quotes around the whole `KEY=VALUE` pair: `--set Theme="Gruvbox Dark"`.

### Precedence

When the same setting is specified in more than one place, the highest-precedence source wins:

1. **CLI `--set`** (highest)
2. **Tape `Set` / `vcr.toml` preset** (a tape `Set` wins over a preset; with multiple `Use`, the later wins)
3. **Built-in defaults** (lowest)

So `--set` always wins, then the tape's own configuration (including any preset it pulls in via `Use`), then the defaults documented in [Configuration Options](xref:docs.reference.configuration-options).

> [!CAUTION]
> Duration values are written differently on the command line. A tape accepts `Set WaitTimeout 30s`, but `--set` passes the raw text to .NET's `TimeSpan` parser, so unit suffixes fail (`--set WaitTimeout=30s` stops with "String '30s' was not recognized as a valid TimeSpan") and a bare integer means **days**. Write durations as `hh:mm:ss`:
>
> ```powershell
> vcr demo.tape --set WaitTimeout=00:00:30 --set InactivityTimeout=00:00:02
> ```
>
> The one exception is `TypingSpeed`, which takes bare milliseconds (`--set TypingSpeed=80`). Other invalid values (for example `--set Cols=wide`) stop the run with a conversion error. See [Duration Parsing](xref:docs.reference.duration-parsing).

## Append an output with -o/--output

`-o`/`--output` adds an output target. Unlike `--set`, it does not replace anything — each `-o` is **appended** to the tape's own `Output` commands:

```powershell
vcr demo.tape -o extra-output.webm
vcr demo.tape --output extra-output.mp4 -o extra-output.png
```

If the tape already declares `Output demo.svg`, the first command above renders both `demo.svg` (from the tape) and `extra-output.webm` (from the CLI). Each target's format is chosen by its extension, exactly as a tape `Output` would be — see [Output Formats](xref:docs.reference.output-formats).

## Batch-render every theme

A loop over `--set Theme` plus a per-theme `-o` is the fastest way to produce a full theme gallery from one tape. PowerShell is the primary form on Windows; a bash equivalent follows.

Because `-o` appends, every iteration also re-renders the tape's own `Output` targets (and needs FFmpeg if one of them is a `.gif`/`.mp4`/`.webm`). For a batch like this, use a tape with no `Output` line, or one cheap `.svg` output you do not mind rewriting.

```powershell
$themes = "Dracula", "Monokai", "Gruvbox Dark", "Nord"
foreach ($theme in $themes) {
    vcr demo.tape --set Theme="$theme" -o "demo-$theme.svg"
}
```

```bash
for theme in Dracula Monokai "Gruvbox Dark" Nord
do
  vcr demo.tape --set Theme="$theme" -o "demo-$theme.svg"
done
```

See [Themes](xref:docs.how-to.themes) for the full list, and run `vcr themes` to print each theme's name and colors. An unknown theme name silently falls back to `Default`, so check spelling if a variant looks wrong.

## Sweep terminal sizes

The same pattern works for any setting. Here, one tape becomes a small and a large size variant:

```powershell
vcr demo.tape --set Cols=80  --set Rows=24 -o demo-small.svg
vcr demo.tape --set Cols=120 --set Rows=40 -o demo-large.svg
```

To generate a grid of size combinations in a loop:

```powershell
$sizes = @(
    @{ Cols = 80;  Rows = 24 },
    @{ Cols = 120; Rows = 40 }
)
foreach ($size in $sizes) {
    vcr demo.tape `
        --set Cols=$($size.Cols) `
        --set Rows=$($size.Rows) `
        -o "demo-$($size.Cols)x$($size.Rows).svg"
}
```

```bash
for size in "80 24" "120 40"
do
  set -- $size
  vcr demo.tape --set Cols=$1 --set Rows=$2 -o "demo-$1x$2.svg"
done
```

## When to use CLI overrides

Reach for `--set` and `-o` when the change is per-invocation: testing a theme or size, iterating during development, or rendering variants from a single source of truth. Keep a setting in the tape (or a [`vcr.toml` preset](xref:docs.how-to.presets)) when it is a permanent, version-controlled property of that recording.

## See also

- [CLI Commands](xref:docs.reference.cli-commands) — every verb and flag, including the full option list for `vcr <tape>`.
- [Configuration Options](xref:docs.reference.configuration-options) — every setting and its default.
- [Choose a Theme](xref:docs.how-to.themes) — the built-in themes and how to apply them.
- [Use Presets with vcr.toml](xref:docs.how-to.presets) — share settings across tapes instead of repeating `--set`.

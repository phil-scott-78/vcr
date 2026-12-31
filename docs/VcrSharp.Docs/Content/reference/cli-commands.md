---
title: "CLI Command Reference"
description: "Factual reference for every vcr command-line verb, its arguments, and its options."
uid: "docs.reference.cli-commands"
order: 4050
---

## Overview

The command-line application is `vcr`. It is a single .NET tool with one default command (no verb) and six named verbs. This page lists every command, its positional arguments, and its options.

| Command | Purpose |
| --- | --- |
| `vcr <tape-file>` | Record/play a tape to its `Output` target(s). |
| `vcr validate <tape-file>` | Parse a tape, resolve presets, and report command counts without recording. |
| `vcr themes` | List the built-in themes. |
| `vcr migrate <directory>` | Factor shared settings out of legacy tapes into a `vcr.toml` preset. |
| `vcr snap <command>` | Run a command and write a static SVG of its final output. |
| `vcr capture <command>` | Run a command and write an animated SVG of its full output. |
| `vcr record [output-tape]` | Interactively record keystrokes and author a `.tape` file. |

> [!NOTE]
> Only `.gif`, `.mp4`, and `.webm` outputs require FFmpeg on `PATH`. SVG, PNG, and frame-directory outputs need no external binaries.

## `vcr <tape-file>` (default)

Record or play a tape to the output target(s) declared by its `Output` lines.

**Positional argument**

- `<tape-file>` — path to the `.tape` file. A missing file exits with code 1 (`Error: Tape file not found: …`).

**Output targets** are chosen by each `Output` path's extension: `.svg`, `.gif`, `.mp4`, `.webm`, `.png`, or an extension-less path for a directory of PNG frames. Any other extension is skipped with a warning and the run still exits 0. Relative output paths resolve against the current directory. See the [output formats reference](xref:docs.reference.output-formats) for per-extension behavior.

Before the shell is launched, the command exits with code 1 if a setting is invalid (`Error: Invalid settings:` followed by one line per problem), or if any output is `.gif`, `.mp4`, or `.webm` and `ffmpeg` is not on `PATH`. A tape with no `Output` at all is allowed; it records and writes only its `Screenshot`s.

**Options**

| Option | Short | Value | Default | Meaning |
| --- | --- | --- | --- | --- |
| `--verbose` | `-v` | flag | off | Enable verbose logging. |
| `--set` | | `KEY=VALUE` | none | Override a setting. Repeatable. |
| `--output` | `-o` | `FILE` | none | Append an extra output target. Repeatable. |

`--set`:

- The key must be a setting name (matched **case-insensitively**). An unknown or removed name stops the run with `--set KEY=VALUE: Unknown setting name 'KEY'`, plus a "Did you mean…?" suggestion when one is close.
- The value is read as a tape `Set` value: durations with units (`--set WaitTimeout=5s`), booleans, numbers, and bare words (`--set Size=fit-height`). A value that is not a single such token — a path, or a name with a space such as `--set Theme="One Dark"` — is taken as a literal string.
- It replaces the matching `Set` from the tape or from a preset, and is exempt from the tape's once-only and before-actions rules.
- When the same key is given more than once, the first value is used.
- The resulting settings go through the same checks as tape settings before the shell launches; see the [configuration options reference](xref:docs.reference.configuration-options).

`-o`/`--output` **appends** to the tape's own `Output` lines rather than replacing them — the tape's outputs are still produced, plus each `-o` target (for example `-o demo.svg -o demo.gif`).

See the [CLI overrides how-to](xref:docs.how-to.cli-overrides) for task-oriented examples.

## `vcr validate <tape-file>`

Parse a tape, resolve its presets and macros, check its settings, then print a count of each resolved command type. Nothing is recorded.

**Positional argument**

- `<tape-file>` — path to the `.tape` file. A missing file exits with code 1.

This command takes no options. It reports parse errors, `vcr.toml` errors, deprecation and `Mode`/`Size` value warnings, and — by applying the settings the way a recording would — wrong-type and out-of-range setting values. It exits with code 1 on any error. It does not see `--set` or `-o` overrides, which exist only on the default command. For the grammar, see the [tape syntax reference](xref:docs.reference.tape-syntax).

## `vcr themes`

List the built-in themes, printing each theme's name, background color, and foreground color. There are ten built-in themes; when recording, an unknown theme name silently falls back to `Default`.

This command takes no positional arguments and no options. For applying themes, see [how to set a theme](xref:docs.how-to.themes).

## `vcr migrate <directory>`

Mine a directory of tapes into a shared `vcr.toml` preset and rewrite each tape to `Use` that preset. **Runs as a dry run by default** — pass `--write` to apply the changes. Each rewrite is equivalence-checked, and a tape whose rewrite would change its resolved configuration or actions is left untouched. Deprecated `StaticOutput`/`FitToContent` settings are emitted as `mode`/`size`.

**Positional argument**

- `<directory>` — directory containing the `.tape` files to migrate. A missing directory exits with code 1.

**Options**

| Option | Short | Value | Default | Meaning |
| --- | --- | --- | --- | --- |
| `--write` | | flag | off (dry run) | Write `vcr.toml` and rewrite the tapes instead of previewing. |
| `--preset` | | `NAME` | `doc` | Name of the generated preset. |
| `--threshold` | | `FRACTION` | `0.6` | Fraction of tapes that must share a setting value for it to move into the preset (never fewer than two tapes). |
| `--recursive` | `-r` | flag | off | Recurse into subdirectories. |

See [how to share settings with presets](xref:docs.how-to.presets) and the [vcr.toml reference](xref:docs.reference.vcr-toml) for working with the presets this command generates.

## `vcr snap <command>`

Run `<command>` and write a **static SVG** screenshot of its final output, cropped to its content.

**Positional argument**

- `<command>` — the shell command to run and capture.

**Options**

| Option | Short | Value | Default | Meaning |
| --- | --- | --- | --- | --- |
| `--output` | `-o` | `FILE` | `output.svg` | Output file path (a single path). |
| `--theme` | | theme name | `Default` | Color theme. An unknown name falls back to `Default`. |
| `--cols` | | int | `80` | Terminal column count. |
| `--rows` | | int | `24` | Terminal row count. |
| `--font-size` | | int (px) | `22` | Font size in pixels. |
| `--disable-cursor` | | flag | off | Hide the cursor in the capture. |
| `--transparent-background` | | flag | off | Omit the background. |
| `--end-buffer` | | duration | `1s` | Sets `EndBuffer`, with the same value rules as `Set EndBuffer`: `ms`/`s`/`m` units, a bare number is seconds. For `capture` it is how long the final frame is held; it has no visible effect on `snap`, which writes a single frame. |
| `--verbose` | `-v` | flag | off | Enable verbose logging. |

> [!IMPORTANT]
> `-o`/`--output` here is a **single** path, not a repeatable, appending list like the default command's `-o`. Whatever extension you give is rewritten to `.svg`.

## `vcr capture <command>`

Run `<command>` and write an **animated SVG** of its full output. `capture` does not crop: the SVG canvas is the terminal grid (`--cols` × `--rows` cells, 80×24 by default), growing only if the output is wider.

**Positional argument**

- `<command>` — the shell command to run and capture.

**Options** — identical to `vcr snap` above, including the single-path `-o` that is rewritten to `.svg`.

To produce GIF, MP4, WebM, PNG, or frame-directory output, or to choose `Size fit`, write a tape and use the default command. See [quick captures without a tape](xref:docs.how-to.quick-capture) for using `snap` and `capture`.

## `vcr record [output-tape]`

Interactively record keystrokes in a real shell and author a `.tape` file. Finish the session by exiting the shell (`exit` or Ctrl+D). This command produces a tape file only — it does not encode any video or SVG. If no input was captured, no file is written.

**Positional argument**

- `[output-tape]` — path of the tape to write. Optional; defaults to `recording.tape`. Missing parent directories are created.

**Options**

| Option | Short | Value | Default | Meaning |
| --- | --- | --- | --- | --- |
| `--shell` | | `pwsh`, `powershell`, `cmd`, `bash`, `zsh`, `fish`, `sh` | platform shell | Shell to launch. A non-default shell is also written as `Set Shell` in the generated tape. |
| `--theme` | | theme name | `Default` | Written as `Set Theme` in the generated tape (omitted when `Default`). An unknown name falls back to `Default`. |
| `--cols` | | int | console width | Sizes the live session **and** is written as `Set Cols`. |
| `--rows` | | int | console height | Sizes the live session **and** is written as `Set Rows`. |
| `--font-size` | | int (px) | `22` | Written as `Set FontSize` in the generated tape (omitted when `22`). |
| `--verbose` | `-v` | flag | off | Enable verbose logging. |

Without `--cols`/`--rows`, the live session uses the current console window size (80×24 if it cannot be read) and no `Set Cols`/`Set Rows` is written, so later playback uses the 80×24 default. `--theme` and `--font-size` affect only the generated tape's header; they do not restyle the live session.

See [how to record interactively](xref:docs.how-to.record-interactively) for a walkthrough of authoring a tape from a live session.

## See also

- [Tape file syntax reference](xref:docs.reference.tape-syntax) — the grammar of the tapes these commands run.
- [Configuration options reference](xref:docs.reference.configuration-options) — every `Set` setting that `--set` can override.
- [vcr.toml reference](xref:docs.reference.vcr-toml) — the preset/macro layer that `vcr migrate` writes and `Use` consumes.
- [Output formats reference](xref:docs.reference.output-formats) — how each `Output` extension is encoded.

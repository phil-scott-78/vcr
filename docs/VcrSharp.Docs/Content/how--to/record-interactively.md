---
title: "Record a Session Interactively"
description: "Drive a real shell and author a .tape file from your keystrokes with vcr record"
uid: "docs.how-to.record-interactively"
order: 2650
---

## Overview

The `record` command launches a real shell, captures everything you type, and writes it out as a
`.tape` file. Instead of hand-writing `Type`, `Enter`, and `Sleep` commands, you just *do* the demo
and let VCR# transcribe it.

This is ideal for:

- Drafting a tape quickly, then refining it by hand
- Capturing a workflow you already know how to perform
- Demos that are easier to perform than to script

Unlike [`snap` and `capture`](xref:docs.how-to.quick-capture), `record` does not produce a GIF or SVG
directly — it produces a tape file you replay (or edit) afterward.

## Record a session

Run `record` with the path you want the tape written to:

```powershell
vcr record demo.tape
```

VCR# launches a shell over an in-process pseudo-terminal and puts your console into raw pass-through
mode, so **the shell takes over your current terminal** — you see the live session and type into it
directly. Commands run for real. When you are done, end the session by typing `exit` (or pressing
`Ctrl+D`). VCR# then restores your console and writes `demo.tape`.

If you omit the path, the tape is written to `recording.tape`.

> [!NOTE]
> `record` captures your keystrokes (the input byte-stream), not the shell's output. That is why it
> works identically in every shell. For the full story, see
> [Interactive recording](xref:docs.explanation.interactive-recording).

> [!NOTE]
> `Ctrl+C` does not end the recording. Your console is in raw mode, so the keystroke goes to the shell
> (interrupting whatever is running there) and is recorded as a `Ctrl+C` line in the tape. To finish,
> exit the shell.

## Replay the recording

The `record` command captures input only; it does not add an `Output` line. To render the tape, add
one and replay it. SVG output needs no extra tooling, so it is the easiest target to start with:

```tape
Output demo.svg
Type "echo hi"
Enter
Sleep 1.2s
```

```powershell
vcr demo.tape
```

You will usually want to open the generated tape and tidy it up — adjust `Sleep` durations, add an
`Output`, or remove a stray keystroke — before rendering. See
[Tape syntax](xref:docs.reference.tape-syntax) and the end-to-end walkthrough in
[Record and replay a session](xref:docs.tutorials.record-and-replay).

## Choose a shell

By default `record` uses your platform shell (PowerShell on Windows, bash on Unix). Record in a
different shell with `--shell`:

```powershell
vcr record demo.tape --shell bash
```

Supported shells: `pwsh`, `powershell`, `cmd`, `bash`, `zsh`, `fish`. When the shell differs from your
platform default, a `Set Shell "..."` line is added to the tape so playback uses the same shell.

## What gets captured

Your keystrokes are transcribed into tape commands:

| You type | Tape command |
|----------|--------------|
| Printable text | `Type "..."` (consecutive characters are merged) |
| Enter | `Enter` |
| Arrows, Home/End, PageUp/PageDown, Delete, … | `Up`, `Down`, `Home`, … (repeats grouped, e.g. `Up 3`) |
| `Ctrl+C`, `Alt+b`, `Shift+Tab`, … | `Ctrl+C`, `Alt+b`, `Shift+Tab` |
| A pause before your next keystroke | `Sleep <duration>` (based on how long you actually paused) |

Multi-byte keystrokes (such as an arrow key, which arrives as `ESC [ A`) reach VCR# in a single read,
so escape sequences stay intact and map to the right key. The trailing `exit` (or `Ctrl+D`) you use to
end the session is stripped automatically. For the full list of key names, see
[Keyboard input](xref:docs.how-to.keyboard-input).

## Options

| Option | Description | Example |
|--------|-------------|---------|
| `[output-tape]` | Path to write the tape (default: `recording.tape`) | `vcr record demo.tape` |
| `--shell` | Shell to record in | `--shell bash` |
| `--theme` | Theme written to the generated tape's `Set Theme` header | `--theme "Dracula"` |
| `--cols` | Width of the recorded shell, also written as `Set Cols` in the tape header (default: your console's width) | `--cols 80` |
| `--rows` | Height of the recorded shell, also written as `Set Rows` in the tape header (default: your console's height) | `--rows 24` |
| `--font-size` | Font size, written as `Set FontSize` in the tape header | `--font-size 18` |
| `-v, --verbose` | Enable verbose logging | `-v` |

> [!IMPORTANT]
> `--font-size` and `--theme` only configure the **generated tape's `Set` header** — they describe how
> the tape looks when you *replay* it, not how the live session appears in your terminal. `--cols` and
> `--rows` do both: they are written to the header **and** size the live shell, so a program you run
> while recording wraps and lays out at that size. Without them the shell takes your console's current
> size and no `Set Cols`/`Set Rows` is written, so the replay falls back to 80×24. A `Set FontSize` or
> `Set Theme` line is written only when the value differs from the default, and an unknown `--theme`
> name falls back to `Default`.

For the full CLI surface, see [CLI commands](xref:docs.reference.cli-commands).

## When to use each command

| Use case | Command |
|----------|---------|
| Author a tape by doing the demo | `record` |
| One-off screenshot of a command's result | [`snap`](xref:docs.how-to.quick-capture) |
| Animated SVG of a command running | [`capture`](xref:docs.how-to.quick-capture) |
| Hand-crafted demo with precise control | a tape file you write yourself |

## Troubleshooting

**No tape file was written.** If you type nothing (or only `exit`), there is nothing to transcribe and
VCR# reports "No tape file was written (no input captured)" instead of creating an empty file.
Keystrokes are captured from the moment the shell starts until you exit.

**Replaying shows nothing.** `record` writes a tape with no `Output`. Add an `Output demo.svg` line
(and replay with `vcr demo.tape`) to render it.

**The replay looks the wrong size or theme.** The tape's appearance comes from its `Set` header, and
without `--cols`/`--rows` none is written for the size (replay uses 80×24). Pass
`--cols`/`--rows`/`--font-size`/`--theme` when recording, or add those `Set` lines to the tape afterward.

**Cross-platform note.** Because `record` captures keystrokes (not shell output), it works the same in
PowerShell, cmd, bash, zsh, and fish. For why, see
[Interactive recording](xref:docs.explanation.interactive-recording).

## See also

- [Record and replay a session](xref:docs.tutorials.record-and-replay) — the full tutorial walkthrough
- [Interactive recording](xref:docs.explanation.interactive-recording) — how keystroke capture works
- [CLI commands](xref:docs.reference.cli-commands) — every `vcr` verb and flag
- [Quick capture with snap and capture](xref:docs.how-to.quick-capture) — render straight to SVG without a tape

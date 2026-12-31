---
title: "Quick Capture Without Tape Files"
description: "Capture a command's output to SVG straight from the command line with vcr snap and vcr capture, no tape file required"
uid: "docs.how-to.quick-capture"
order: 2620
---

## Overview

The `snap` and `capture` commands record a single shell command directly from the command line, with **no tape file** to author. Run one command, get one SVG. They are ideal for:

- Quick one-off screenshots of command output
- CI/CD pipelines generating documentation
- Scripted generation of terminal visuals

Both commands always produce **SVG**. The `-o`/`--output` option is a **single path** (default `output.svg`), and any non-`.svg` extension is silently rewritten to `.svg` — you cannot get a PNG, GIF, or video from `snap`/`capture`. Because the output is SVG, these commands need **no FFmpeg and no monospace font**: you can run them on a clean machine with just the `vcr` tool installed.

> [!TIP]
> SVG is the zero-setup format. FFmpeg is only required for `.gif`/`.mp4`/`.webm`, and `snap`/`capture` never emit those — so there is nothing extra to install.

## Snap: a static screenshot of the final output

`vcr snap` runs your command, lets the output settle, and writes a **static SVG of the final state**. It **forces fit-to-content**, so the SVG is cropped to the smallest rectangle that holds the output (no trailing blank rows or padding columns).

```powershell
vcr snap "echo Hello World" -o hello.svg
```

`snap` runs the command in your platform shell (PowerShell on Windows, bash elsewhere), waits for the process to exit, then captures one frame. The wait is capped at 15 seconds — see [Troubleshooting](#troubleshooting) for longer commands.

<VcrTape src="../demos/quick-snap.svg" />

Because it is cropped and static, `snap` is the right choice for documentation figures, README images, and deterministic CI screenshots.

### Examples

```powershell
# A canvas/TUI screenshot at an explicit grid size
vcr snap "dotnet run --project ./Example canvas" -o canvas.svg --cols 82 --rows 16

# A styled, cursor-free screenshot on a transparent background
vcr snap "Get-ChildItem" -o files.svg --theme "Dracula" --disable-cursor --transparent-background
```

## Capture: an animated recording of the whole run

`vcr capture` runs your command and writes an **animated SVG of the whole run** — every frame from start to finish. Unlike `snap`, it does **not** force fit-to-content, so the recording keeps the full `--cols` x `--rows` viewport (the size the command actually ran at).

```powershell
vcr capture "dotnet --version" -o ver.svg
```

`capture` records a frame each time the screen changes and decides the command is finished once the output has been quiet for 5 seconds (or after 2 minutes in total), then renders an event-driven animated SVG. That quiet wait is not part of the animation: the SVG holds its final frame for 1 second after the last screen change, or for as long as you ask with `--end-buffer`:

```powershell
vcr capture "dotnet --version" -o ver.svg --end-buffer 3s
```

<VcrTape src="../demos/quick-capture.svg" />

Reach for `capture` when the *process* is the point — a build streaming progress, a tool printing as it works.

### Examples

```powershell
# A build recording at a larger grid
vcr capture "dotnet build" -o build.svg --cols 100 --rows 30

# A themed, cursor-free recording
vcr capture "git status; git log --oneline -5" -o git.svg --theme "One Dark" --disable-cursor
```

## Options

Both commands take the same options:

| Option | Description |
|--------|-------------|
| `-o, --output` | Single output path. Any non-`.svg` extension is rewritten to `.svg`. |
| `--theme` | Terminal color theme (the raw name is passed through as `Set Theme` and resolved later). |
| `--cols` | Terminal width in columns (default `80`). |
| `--rows` | Terminal height in rows (default `24`). |
| `--font-size` | Font size in pixels (default `22`). |
| `--disable-cursor` | Hide the cursor in the output. |
| `--transparent-background` | Render on a transparent background. SVG supports real alpha, so this works. |
| `--end-buffer` | How long `capture` holds the final frame after the last screen change (default `1s`). Units `ms`/`s`/`m`; a bare number means seconds. No visible effect on `snap`, which writes a single frame. |
| `-v, --verbose` | Enable verbose logging. |

> [!NOTE]
> An unknown `--theme` name silently falls back to `Default`. Names are case-insensitive, but spelling and spaces matter (`"One Dark"`, not `OneDark`). Run `vcr themes` to list the built-in themes. See [Apply a theme](xref:docs.how-to.themes).

## snap vs capture vs tape files

| Feature | `snap` | `capture` | Tape file |
|---------|--------|-----------|-----------|
| Output | Static SVG | Animated SVG | SVG, PNG, GIF, MP4, WebM, frames |
| Fit-to-content | Forced | No (full viewport) | Opt-in (`Set Size fit`) |
| Commands | Single command | Single command | Multiple commands |
| Typing simulation | No | No | Yes (`Type`) |
| Setup required | None | None | Author a `.tape` file |
| Best for | Doc figures, CI shots | Process recordings | Complex demos |

Reach for a tape file when you need simulated typing, multiple commands with precise timing, `Wait`/`Sleep`/`Hide`/`Show` choreography, or a non-SVG output format. If you are new to tapes, start with [Getting started](xref:docs.tutorials.getting-started).

> [!TIP]
> For a hand-authored static figure with the same crop behavior as `snap`, use a tape with `Set Mode static` and `Set Size fit`. See [Build static widgets](xref:docs.how-to.static-widgets).

## Troubleshooting

**`snap` fails with "Wait command timed out".** `snap` waits at most 15 seconds for the command to exit, and no `snap` option raises that limit. For a slower command, use a tape and set `WaitTimeout`:

```tape
Set Mode static
Set WaitTimeout 2m
Output "output.svg"
Exec "slow-command"
Wait
```

**`snap` captures too early.** The wait also ends as soon as any line on screen ends with `>` (it is matched as a shell prompt). If your command prints such a line before it finishes, use the tape above with an explicit `Wait /pattern/` for text that marks the end. (A pattern `Wait` fails the recording if the command exits without printing it.)

**The `capture` animation restarts before the last frame can be read.** Hold it longer with `--end-buffer 3s`.

**`capture` stops before the command finishes.** `capture` ends when the output has been quiet for 5 seconds. For a command with longer silences, use a tape and raise `InactivityTimeout` — see [Tune capture timing](xref:docs.how-to.timing).

**Terminal dimensions are wrong.** Set them explicitly:

```powershell
vcr snap "command" -o output.svg --cols 100 --rows 30
```

**The command seems to do nothing.** Add verbose logging to see what is happening:

```powershell
vcr snap "command" -o output.svg -v
```

## See also

- [CLI commands reference](xref:docs.reference.cli-commands) — every verb and option in full
- [Take screenshots mid-recording](xref:docs.how-to.screenshots) — `Screenshot` inside a tape
- [Build static widgets](xref:docs.how-to.static-widgets) — `Mode static` + `Size fit` from a tape

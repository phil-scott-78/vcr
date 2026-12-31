---
title: "Configuration Options Reference"
description: "Complete catalog of every VCR# Set setting: name, type, default, and what it currently affects."
uid: "docs.reference.configuration-options"
order: 4200
---

This page is the exhaustive catalog of every VCR# setting. Settings are configured with the `Set`
command in a tape file (see <xref:docs.reference.tape-syntax>), with a preset key in a
`vcr.toml` (see <xref:docs.reference.vcr-toml>), or from the command line with `--set` (see
<xref:docs.reference.cli-commands>).

Setting names are **case-insensitive**.

Several settings are accepted by the parser but are not read by the recorder or any renderer. They
are listed here, marked **Accepted; currently has no effect.**

## Setting in a tape file

```tape
Set Theme "Dracula"
Set Cols 80
Set FontSize 18
```

> [!IMPORTANT]
> Ordering rules for tape files: every `Set` must appear **before** any action command (`Type`,
> key presses, `Sleep`, `Wait`, `Hide`, `Show`, `Screenshot`, `Exec`, `Run`), and **no setting may
> be set twice**. A duplicate `Set`, or a `Set` placed after an action, is a parse error. Settings
> cannot change mid-recording.

## Overriding from the CLI

The default `vcr` command accepts repeatable `--set KEY=VALUE` and `-o|--output FILE` options:

```bash
vcr demo.tape --set Theme=Nord --set FontSize=24 -o extra.png
```

A `--set` override replaces a matching `Set` from the tape or a preset (key match is
case-insensitive) and is exempt from the once-only / ordering rules above. It is applied **without
validation**: a key that is not a setting name is silently ignored. Duration values given through
`--set` cannot use unit suffixes; see <xref:docs.reference.duration-parsing>.

Precedence, highest to lowest:

1. CLI `--set`
2. Tape `Set`
3. `vcr.toml` preset keys pulled in by `Use`
4. Built-in defaults

## Terminal and sizing

| Setting | Type | Default | Meaning |
| --- | --- | --- | --- |
| `Cols` | int | `80` | Terminal width in character columns. Must be 1–10000. |
| `Rows` | int | `24` | Terminal height in character rows. Must be 1–10000. |
| `Size` | word | `grid` | Canvas sizing for **SVG only**: `grid`, `fit`, or `fit-height`. See [Size](#size). Ignored for every non-SVG format. |

The cell size is fixed by `FontSize`: a cell is `round(FontSize × 0.6)` pixels wide and
`round(FontSize × 1.2)` pixels tall. Raster output is exactly `Cols × cell width` by
`Rows × cell height`, plus `Padding` on every side. There is no `Set Width` or `Set Height`.

### Size

| Value | Effect on SVG output |
| --- | --- |
| `grid` (default) | The canvas is at least **1200×600 pixels** and grows to contain the terminal grid when the grid is larger. A small grid (for example `Cols 40`, `Rows 5`) therefore sits in the top-left of a 1200×600 canvas. |
| `fit` | Crops **both** dimensions to the measured content extent. |
| `fit-height` (alias `fit-rows`) | Crops **height** to content. Keeps the full `Cols` width **only when `Cols` is set explicitly**; with `Cols` unset it behaves like `fit`. |

`Size` applies to animated SVG `Output` and to `.svg` `Screenshot`s.

The hyphenated form **must be quoted** in a tape, because a hyphen cannot appear in a bare word:

```tape
Set Size "fit-height"
```

Hyphens and underscores are stripped before comparison, so `fit-height`, `fit_height`, and
`fitheight` are equivalent, and the last two parse without quotes. **Any value beginning with
`fit`** enables cropping; a value that is not one of `grid`, `fit`, `fit-height`, `fit-rows`
produces a warning (not an error) and is treated as `fit` if it starts with `fit`, otherwise as
`grid`.

> [!IMPORTANT]
> Under `Mode static`, an `.svg` `Output` is **always cropped to content**, so `grid` and `fit` give
> the same result there, and only `fit-height` (with `Cols` set) changes it.

## Fonts

| Setting | Type | Default | Meaning |
| --- | --- | --- | --- |
| `FontSize` | int (px) | `22` | Font size in pixels. Also determines the cell size (see above). |
| `FontFamily` | string | `monospace` | **Raster:** the font to load. If it is not installed, VCR# tries Cascadia Mono, Cascadia Code, Consolas, Courier New, DejaVu Sans Mono, then the first installed font of any kind; it fails only when no fonts are installed at all. **SVG:** the name is written into the SVG's `font-family` CSS and resolved by the viewer; nothing is loaded. |
| `LetterSpacing` | float | `1.0` | Accepted; currently has no effect. |
| `LineHeight` | float | `1.0` | Accepted; currently has no effect. |

## Animation and video

| Setting | Type | Default | Meaning |
| --- | --- | --- | --- |
| `Framerate` | int | `50` | GIF/MP4/WebM: the FFmpeg `fps` filter value. Animated SVG: the rate captured states are thinned to. |
| `PlaybackSpeed` | float | `1.0` | Playback-speed multiplier for **GIF, MP4, and WebM only** (`> 1.0` is faster). A value `≤ 0` is treated as `1.0`. SVG ignores it. |
| `Loop` | bool | `true` | When `false`, the animation plays once and holds the final frame. Applies to SVG and GIF. Ignored when `LoopCount` is set. |
| `LoopCount` | int | unset | Number of plays before holding the final frame. Overrides `Loop`. Applies to SVG and GIF. |
| `LoopOffset` | float | `0` | Accepted; currently has no effect. |
| `MaxColors` | int | `256` | GIF palette size. **GIF only.** Values below 4 are raised to 4 at encode time. |

The exact FFmpeg arguments these produce are in <xref:docs.reference.ffmpeg-options>.

## Styling

| Setting | Type | Default | Meaning |
| --- | --- | --- | --- |
| `Theme` | string | `Default` | Color theme. Case-insensitive match; an unknown name falls back to `Default`. See <xref:docs.how-to.themes>. |
| `Padding` | int (px) | `0` | Blank space around the terminal content on every side. Honored by SVG and by raster output. |
| `CursorBlink` | bool | `true` | Blink the cursor in **SVG** output. Raster output draws a steady cursor regardless. |
| `DisableCursor` | bool | `false` | When `true`, the cursor is not drawn in any output or screenshot. |
| `TransparentBackground` | bool | `false` | Do not paint the theme background. The result depends on the format — see <xref:docs.reference.output-formats>. Leave it `false` for GIF and MP4. |

Every format captures only the visible grid, never scrollback.

## SVG-only

These affect SVG output (`Output *.svg` and `Screenshot *.svg`) and are ignored for other formats.
`Size` (above) is also SVG-only.

| Setting | Type | Default | Meaning |
| --- | --- | --- | --- |
| `SvgIntrinsicSize` | bool | `true` | Emit explicit `width`/`height` (px) on the root `<svg>` (in addition to `viewBox`) so an `<img>` embed has a stable intrinsic size. `false` = `viewBox` only. |
| `SvgMetadata` | bool | `true` | Emit `data-*` attributes on the root `<svg>`: `data-cols`, `data-rows`, `data-font-size`, `data-cell-width`, `data-cell-height`, `data-padding`. When the SVG is cropped, `data-cols`/`data-rows` report the cropped extent. |

## Capture mode

| Setting | Type | Default | Meaning |
| --- | --- | --- | --- |
| `Mode` | word | `animated` | `animated` or `static`. |

`Mode static` changes exactly one thing: each **`.svg` `Output`** is written as a single static
frame of the final screen, cropped to its content, instead of an animation.

- A `.png` `Output` is unaffected: it is the final frame at full grid size in either mode.
- `.gif`, `.mp4`, `.webm`, and frame-directory outputs are **not rejected**; they encode exactly as
  they do in `animated` mode.
- The recording itself runs the same way in both modes.
- A value other than `animated` or `static` produces a warning and is treated as `animated`.

```tape
Output table.svg
Set Mode static
Exec "my-tui --render-table"
```

## Behavior and timing

| Setting | Type | Default | Meaning |
| --- | --- | --- | --- |
| `Shell` | string | first available of `pwsh`, `powershell`, `cmd` (Windows) / `bash` (Unix) | Shell launched for the session: `pwsh`, `powershell`, `cmd`, `bash`, `zsh`, `fish`, or `sh`. A full path is matched by its file name; an unrecognized name is launched with the `bash` configuration. |
| `WorkingDirectory` | string | current directory | Working directory for the shell. |
| `TypingSpeed` | duration | `60ms` | Delay between characters for `Type`, and between repeats of a special key. A **bare number = milliseconds** here. |
| `WaitTimeout` | duration | `15s` | Maximum time a `Wait` blocks before failing. |
| `InactivityTimeout` | duration | `5s` | After the last tape command, how long the screen must stay unchanged before the recording ends. |
| `MaxWaitForInactivity` | duration | `120s` | Upper bound on that end-of-tape wait, and on a settling `Screenshot`. |
| `ScreenshotWaitForInactivity` | bool | `false` | Make `Screenshot` wait for the screen to stop changing before capturing. |
| `ScreenshotInactivityTimeout` | duration | `500ms` | How long the screen must be unchanged for a settling `Screenshot`. Only used when `ScreenshotWaitForInactivity` is `true`. |
| `StartWaitTimeout` | duration | `10s` | Accepted; currently has no effect. |
| `StartBuffer` | duration | `0ms` | Accepted; currently has no effect. |
| `EndBuffer` | duration | `100ms` | Accepted; currently has no effect. |
| `HoldDuration` | duration | (alias) | Alias of `EndBuffer`. Accepted; currently has no effect. |
| `StartupDelay` | duration | `3.5s` | Accepted; currently has no effect. |

The time the final frame is held comes from the end-of-tape wait (`InactivityTimeout`), plus any
trailing `Sleep`.

> [!CAUTION]
> **Always write a unit on `Set` durations.** A bare integer in a duration setting other than
> `TypingSpeed` means **days** (`Set WaitTimeout 2` is two days), and a bare decimal is an error.
> Use `ms` or `s`; the minutes suffix `m` is a parse error in a `Set` value (`Set WaitTimeout 120s`,
> not `2m`).
> Full rules are in <xref:docs.reference.duration-parsing>.

## Deprecated settings

These still parse but emit a warning. Prefer `Mode` and `Size`.

| Deprecated | Replacement |
| --- | --- |
| `Set StaticOutput true` / `false` | `Set Mode static` / `Set Mode animated` |
| `Set FitToContent true` / `false` | `Set Size fit` / `Set Size grid` |

`vcr migrate` rewrites these into `mode`/`size` preset keys.

## Removed settings

These names are parse errors (`Unknown setting name`):

| Removed | Use instead |
| --- | --- |
| `Width`, `Height` | `Cols`, `Rows` |
| `WaitPattern` | a `/regex/` argument on `Wait` |
| `CssVariables` | — |
| `Margin`, `MarginFill`, `WindowBarSize`, `BorderRadius` | — (`Padding` is the only spacing setting) |

## What is checked

At **parse time** (also reported by `vcr validate`):

- An unknown setting name, a duplicate `Set`, or a `Set` after an action command is a parse error.
- An unknown setting key in a preset that a tape `Use`s is a config error.

At **record time**:

- `Cols` and `Rows` must each be between 1 and 10000.
- Raster frames must be at least 1×1 and at most 100,000,000 pixels; otherwise the run fails and
  asks you to reduce `Cols`/`Rows` or `FontSize`.
- A value of the wrong type (for example `Set Cols abc`, `Set FontSize 18.5`, or a duration that
  does not parse) fails with a format error.

**Not checked:**

- Numeric ranges. `Framerate`, `MaxColors`, `LoopCount`, `FontSize`, `Padding`, and
  `PlaybackSpeed` accept any number. Intended ranges are `Framerate` 1–120, `MaxColors` 1–256,
  `LoopCount` > 0, `FontSize` > 0, `Padding` ≥ 0, `PlaybackSpeed` > 0; values outside them are
  passed to the renderer or to FFmpeg as given, except where a row above says otherwise.
- The `Mode static` output extensions (see [Capture mode](#capture-mode)).
- Whether `WorkingDirectory` exists. The path is handed to the shell launch as given.
- `Mode` and `Size` values (warning only).
- Values given with `--set`, and `--set` key names.

## Complete example

```tape
# A static SVG of a finished TUI table, cropped to content.
Output table.svg

Set Mode static
Set Theme "One Dark"
Set Cols 100
Set Rows 40
Set Padding 16
Set FontSize 22
Set DisableCursor true
Set InactivityTimeout 3s

Exec "my-tui --render-table"
```

## See also

- <xref:docs.reference.tape-syntax> — the full tape grammar, including how `Set` fits with action commands.
- <xref:docs.reference.duration-parsing> — what a number without a unit means in each position.
- <xref:docs.reference.output-formats> — per-format behavior and transparency.
- <xref:docs.reference.vcr-toml> — sharing settings across tapes.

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

Six settings still parse but do nothing and print a deprecation warning. They are listed under
[Deprecated settings](#deprecated-settings).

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
case-insensitive) and is exempt from the once-only / ordering rules above. The key must be a
setting name, the value is read the way a tape `Set` value is, and the result goes through the same
checks as any other setting (see [What is checked](#what-is-checked)).

Precedence, highest to lowest:

1. CLI `--set`
2. Tape `Set`
3. `vcr.toml` preset keys pulled in by `Use`
4. Built-in defaults

## Terminal and sizing

| Setting | Type | Default | Meaning |
| --- | --- | --- | --- |
| `Cols` | int | `80` | Terminal width in character columns. 1–10000. |
| `Rows` | int | `24` | Terminal height in character rows. 1–10000. |
| `Size` | word | `grid` | Canvas sizing for **SVG only**: `grid`, `fit`, or `fit-height`. See [Size](#size). Ignored for every non-SVG format. |

The cell size is fixed by `FontSize`: a cell is `round(FontSize × 0.6)` pixels wide and
`round(FontSize × 1.2)` pixels tall. Raster output is exactly `Cols × cell width` by
`Rows × cell height`, plus `Padding` on every side. There is no `Set Width` or `Set Height`.

### Size

| Value | Effect on SVG output |
| --- | --- |
| `grid` (default) | The canvas is the terminal grid: `Cols` × cell width by `Rows` × cell height (80×24 cells when unset), plus `Padding` on every side — the same size as raster output. It grows if captured content is wider or taller than the grid. |
| `fit` | Crops **both** dimensions to the measured content extent. |
| `fit-height` (alias `fit-rows`) | Crops **height** to content. Keeps the full `Cols` width **only when `Cols` is set explicitly**; with `Cols` unset it behaves like `fit`. |

`Size` applies to animated SVG `Output` and to `.svg` `Screenshot`s.

```tape
Set Size fit-height
```

Hyphens and underscores are stripped before comparison, so `fit-height`, `fit_height`, and
`fitheight` are equivalent. **Any value beginning with `fit`** enables cropping; a value that is
not one of `grid`, `fit`, `fit-height`, `fit-rows` produces a warning (not an error) and is treated
as `fit` if it starts with `fit`, otherwise as `grid`.

> [!IMPORTANT]
> Under `Mode static`, an `.svg` `Output` is **always cropped to content**, so `grid` and `fit` give
> the same result there, and only `fit-height` (with `Cols` set) changes it.

## Fonts

| Setting | Type | Default | Meaning |
| --- | --- | --- | --- |
| `FontSize` | int (px) | `22` | Font size in pixels; must be greater than 0. Also determines the cell size (see above). |
| `FontFamily` | string | `monospace` | Must not be empty. **Raster:** the font to load. If it is not installed, VCR# tries Cascadia Mono, Cascadia Code, Consolas, Courier New, DejaVu Sans Mono, then the first installed font of any kind; it fails only when no fonts are installed at all. **SVG:** the name is written into the SVG's `font-family` CSS and resolved by the viewer; nothing is loaded. |

## Animation and video

| Setting | Type | Default | Meaning |
| --- | --- | --- | --- |
| `Framerate` | int | `50` | 1–120. GIF/MP4/WebM: the FFmpeg `fps` filter value. Animated SVG: the rate captured states are thinned to. |
| `PlaybackSpeed` | float | `1.0` | Playback-speed multiplier for **GIF, MP4, and WebM only** (`> 1.0` is faster). Must be greater than 0. SVG ignores it. |
| `Loop` | bool | `true` | When `false`, the animation plays once and holds the final frame. Applies to SVG and GIF. Ignored when `LoopCount` is set. |
| `LoopCount` | int | unset | Must be greater than 0. Number of plays before holding the final frame. Overrides `Loop`. Applies to SVG and GIF. |
| `MaxColors` | int | `256` | GIF palette size, 1–256. **GIF only.** Values below 4 are raised to 4 at encode time. |

The exact FFmpeg arguments these produce are in <xref:docs.reference.ffmpeg-options>.

## Styling

| Setting | Type | Default | Meaning |
| --- | --- | --- | --- |
| `Theme` | string | `Default` | Color theme. Case-insensitive match; an unknown name falls back to `Default`. See <xref:docs.how-to.themes>. |
| `Padding` | int (px) | `0` | Must not be negative. Blank space around the terminal content on every side. Honored by SVG and by raster output. |
| `CursorBlink` | bool | `true` | Blink the cursor in **SVG** output. Raster output draws a steady cursor regardless. |
| `DisableCursor` | bool | `false` | When `true`, the cursor is not drawn in any output or screenshot. |
| `TransparentBackground` | bool | `false` | Do not paint the theme background. Honored by SVG, PNG, frame directories, and WebM. GIF and MP4 are always drawn on the theme background. |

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

Under `Mode static`:

- **Every `Output` must be `.svg` or `.png`** (including outputs added with `-o`). Any other target
  is rejected before recording starts.
- Each `.svg` `Output` is written as a single static frame of the final screen, cropped to its
  content, instead of an animation.
- A `.png` `Output` is the final frame at full grid size, the same as in `animated` mode.
- The recording itself runs the same way in both modes.

A value other than `animated` or `static` produces a warning and is treated as `animated`.

```tape
Output table.svg
Set Mode static
Exec "my-tui --render-table"
```

## Behavior and timing

| Setting | Type | Default | Meaning |
| --- | --- | --- | --- |
| `Shell` | string | first available of `pwsh`, `powershell`, `cmd` (Windows) / `bash` (Unix) | Shell launched for the session: `pwsh`, `powershell`, `cmd`, `bash`, `zsh`, `fish`, or `sh`. A full path is matched by its file name; an unrecognized name is launched with the `bash` configuration. |
| `WorkingDirectory` | string | current directory | Working directory for the shell. Must exist. |
| `TypingSpeed` | duration | `60ms` | Delay between characters for `Type`, and between repeats of a special key. Must not be negative. A **bare number = milliseconds** here. |
| `WaitTimeout` | duration | `15s` | Maximum time a `Wait` blocks before failing. Must be greater than 0. |
| `InactivityTimeout` | duration | `5s` | After the last tape command, how long the screen must stay unchanged before VCR# treats the output as finished. Must not be negative. |
| `MaxWaitForInactivity` | duration | `120s` | Upper bound on that wait, and on a settling `Screenshot`. Must not be negative. |
| `ScreenshotWaitForInactivity` | bool | `false` | Make `Screenshot` wait for the screen to stop changing before capturing. |
| `ScreenshotInactivityTimeout` | duration | `500ms` | How long the screen must be unchanged for a settling `Screenshot`. Only used when `ScreenshotWaitForInactivity` is `true`. |
| `EndBuffer` | duration | `1s` | How long the final frame is held. The recording ends this long after the last screen change or the end of the tape's commands, whichever is later. Must not be negative. Applies to animated SVG, GIF, MP4, WebM, and frame-directory timing; a looping animation holds this long before restarting. |
| `HoldDuration` | duration | (alias) | Alias of `EndBuffer` — sets the same value. |

**How a recording ends.** After the last tape command, VCR# waits until the screen has been
unchanged for `InactivityTimeout` (at most `MaxWaitForInactivity`, and at least 2 seconds when the
tape has an `Exec`) so that late output is captured. That idle wait is not part of the recording:
the recorded length is the later of the last screen change and the end of the tape's commands, plus
`EndBuffer`. A trailing `Sleep` counts as part of the tape's commands.

A duration value is a number with `ms`, `s`, or `m`. A number without a unit is **seconds**, except
for `TypingSpeed`, where it is **milliseconds**. All accepted forms are in
<xref:docs.reference.duration-parsing>.

## Deprecated settings

These still parse but print a warning when the tape is validated or recorded.

**Superseded** — still take effect; prefer the replacement:

| Deprecated | Replacement |
| --- | --- |
| `Set StaticOutput true` / `false` | `Set Mode static` / `Set Mode animated` |
| `Set FitToContent true` / `false` | `Set Size fit` / `Set Size grid` |

`vcr migrate` rewrites these two into `mode`/`size` preset keys.

**No effect** — the value is type-checked and then ignored:

| Setting | Type | Status | Warning text |
| --- | --- | --- | --- |
| `StartupDelay` | duration | Deprecated; has no effect. | `it has no effect; the shell starts immediately` |
| `StartWaitTimeout` | duration | Deprecated; has no effect. | `it has no effect; recording starts when the shell is ready` |
| `StartBuffer` | duration | Deprecated; has no effect. | `it has no effect; leading blank frames are trimmed automatically` |
| `LoopOffset` | float | Deprecated; has no effect. | `it has no effect; use 'Set EndBuffer' to hold the final frame before the loop restarts` |
| `LetterSpacing` | float | Deprecated; has no effect. | `it has no effect; the cell width is fixed by FontSize` |
| `LineHeight` | float | Deprecated; has no effect. | `it has no effect; the cell height is fixed by FontSize` |

The full warning reads, for example:

```text
⚠ line 1: 'Set StartupDelay' is deprecated — it has no effect; the shell starts immediately.
```

## Removed settings

These names are parse errors (`Unknown setting name`):

| Removed | Use instead |
| --- | --- |
| `Width`, `Height` | `Cols`, `Rows` |
| `WaitPattern` | a `/regex/` argument on `Wait` |
| `CssVariables` | — |
| `Margin`, `MarginFill`, `WindowBarSize`, `BorderRadius` | — (`Padding` is the only spacing setting) |

## What is checked

Settings are checked by `vcr validate` and by `vcr <tape>` **before the shell is launched**. The
checks cover values from the tape, from presets, and (when recording) from `--set`.

**Parse errors** (reported with the tape line):

- An unknown setting name, with a "Did you mean…?" suggestion when one is close.
- A duplicate `Set`, or a `Set` after an action command.
- A value of the wrong type: `Invalid value 'wide' for setting 'Cols'`. This covers non-numeric
  values for numeric settings, a decimal for an integer setting such as `FontSize`, anything but
  `true`/`false` for a boolean, and an unreadable duration.

**Invalid settings.** Out-of-range values are collected and printed together, one line per
problem, under `Error: Invalid settings:`; the command exits with code 1.

| Setting | Rule |
| --- | --- |
| `Cols`, `Rows` | 1–10000 |
| `FontSize` | greater than 0 |
| `Framerate` | 1–120 |
| `PlaybackSpeed` | greater than 0 |
| `MaxColors` | 1–256 |
| `LoopCount` | greater than 0 |
| `Padding` | not negative |
| `TypingSpeed` | not negative |
| `WaitTimeout` | greater than 0 |
| `InactivityTimeout`, `MaxWaitForInactivity` | not negative |
| `EndBuffer` (`HoldDuration`) | not negative |
| `Shell`, `FontFamily` | not empty |
| `WorkingDirectory` | the directory must exist |
| `Mode static` | every `Output` must be `.svg` or `.png` |

**Warnings only:** an unrecognized `Mode` or `Size` value, and every name under
[Deprecated settings](#deprecated-settings).

**Not checked:** `Theme` (an unknown name falls back to `Default`), `Shell` names (an unrecognized
shell is launched with the `bash` configuration), and the values of the no-effect deprecated
settings beyond their type. A tape with no `Output` is allowed.

Separately, raster output fails at encode time if a frame would exceed 100,000,000 pixels; reduce
`Cols`/`Rows` or `FontSize`.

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

---
title: "Output Formats and Transparency Reference"
description: "Every output format VCR# can produce, with renderer, animation, transparency, FFmpeg, and font requirements."
uid: "docs.reference.output-formats"
order: 4450
---

VCR# picks an output format from the **file extension** of each `Output` path (or `-o`/`--output` on
the command line). The extension is matched case-insensitively. This page is the reference for
every format: what renders it, whether it animates, how it handles transparency, and what it needs
installed.

```tape
Output demo.svg     # animated SVG
Output demo.png     # single final PNG frame
Output demo.gif     # animated GIF (FFmpeg)
Output frames/      # extension-less path = a directory of PNG frames + manifest
```

A tape may declare several `Output` lines; every format is produced from one recording pass.

## Format matrix

| Output | Rendered by | Animated? | `TransparentBackground true` | Needs FFmpeg? | Needs a font? |
| --- | --- | --- | --- | --- | --- |
| `.svg` | SVG renderer (text/XML) | Yes, or one static frame with `Mode static` | Alpha | No | No |
| `.png` | Raster renderer | No (final frame only) | Alpha | No | Yes |
| no extension (directory) | Raster renderer → PNG sequence + `frames.txt` | Frame sequence | Alpha, per frame | No | Yes |
| `.gif` | Raster frames → FFmpeg `palettegen`/`paletteuse` | Yes | Ignored — theme background | **Yes** | Yes |
| `.mp4` | Raster frames → FFmpeg `libx264` | Yes | Ignored — theme background | **Yes** | Yes |
| `.webm` | Raster frames → FFmpeg `libvpx-vp9` | Yes | Alpha | **Yes** | Yes |

Common to all formats:

- **Unsupported extensions are skipped.** An `Output` with any other extension (for example `.bmp`)
  is not written; `vcr` prints a warning naming the file and still exits 0.
- **Relative paths** resolve against the directory `vcr` is run from. Missing parent directories are
  created.
- **Only the visible grid** is rendered — `Cols`×`Rows`, default 80×24 — never scrollback.
- **Fonts.** SVG output loads no font: it writes text elements and draws box-drawing, block, and
  powerline glyphs as vector paths. Raster output (PNG, frames, GIF, MP4, WebM) loads a real font:
  the `FontFamily` setting, then Cascadia Mono, Cascadia Code, Consolas, Courier New, DejaVu Sans
  Mono, then the first installed font of any kind. It fails only when the system has no fonts.
- **Settings honored by every format:** `Theme`, `FontSize`, `Padding`, `DisableCursor`, `Cols`,
  `Rows`.

## Transparency

`Set TransparentBackground true` (and `vcr snap`/`vcr capture --transparent-background`) asks the
renderer not to paint the theme background.

| Format | Result |
| --- | --- |
| `.svg` | Transparent — the background `<rect>` is omitted. |
| `.png` | Transparent — RGBA PNG. |
| directory (frames) | Transparent — each PNG frame is RGBA. |
| `.webm` | Transparent — VP9 encoded as `yuva420p` (WebM always uses that pixel format; the setting decides whether the frames have a background). |
| `.gif` | **Opaque.** Always drawn on the theme background; the setting is ignored. |
| `.mp4` | **Opaque.** Always drawn on the theme background; the setting is ignored. |

One tape can therefore declare a transparent `.svg` or `.webm` alongside a `.gif` or `.mp4`; the
latter two simply keep the theme background.

<VcrTape src="../demos/transparent.svg" />

For a worked walkthrough see [how to make a recording transparent](xref:docs.how-to.transparency).

## SVG

- **Animated by default.** With `Set Mode static`, an `.svg` output is a single frame of the final
  screen instead (see [Mode static](#mode-static)).
- Capture is event-driven (one state per screen change). For SVG the states are then thinned to
  `Framerate`: within each `1/Framerate` window only the last state is kept, plus the first and
  final states.
- `FontFamily` is written into the SVG's CSS as a name; the viewer resolves it.
- `Loop` / `LoopCount` set the animation's `repeatCount` (see [Loop behavior](#loop-behavior)).
- `CursorBlink`, `SvgIntrinsicSize`, and `SvgMetadata` apply only to SVG.
- `PlaybackSpeed` is ignored.

**Canvas size** is controlled by `Size`:

| `Size` value | Canvas |
| --- | --- |
| `grid` (default) | The terminal grid — `Cols`×`Rows` cells (80×24 when unset) plus `Padding` — the same pixel size as raster output. Grows if content is wider or taller. |
| `fit` | Cropped in both dimensions to the content. |
| `fit-height` (alias `fit-rows`) | Height cropped to content; full `Cols` width kept only when `Cols` is set explicitly. |

Spelling rules for `Size` are in the
[configuration options reference](xref:docs.reference.configuration-options).

## PNG

`.png` writes a **single frame** — the final screen — at full grid size. With
`Set TransparentBackground true` it has a transparent background.

```tape
Output result.png
Set TransparentBackground true
Exec "dotnet --version"
```

`Size` and `Mode` have no effect on a `.png` output. To capture an intermediate frame instead of the
final one, use [Screenshot](xref:docs.how-to.screenshots).

## Frame directory (extension-less path)

An `Output` path with **no extension** is treated as a directory. VCR# writes the recording as a
numbered PNG sequence plus a `frames.txt` manifest:

```tape
Output frames/
Type "echo hello"
Enter
```

```text
frames/frame-00000.png
frames/frame-00001.png
…
frames/frames.txt
```

- Files are named `frame-NNNNN.png` — zero-based, five digits.
- There is one PNG per distinct screen state, not one per tick of `Framerate`.
- Leading blank frames are dropped.
- Each frame is an RGBA PNG, so the directory honors `TransparentBackground`.
- FFmpeg is not invoked.

`frames.txt` is an FFmpeg [concat-demuxer](https://ffmpeg.org/ffmpeg-formats.html#concat-1) manifest.
It lists each PNG by file name with its `duration` in seconds (minimum 0.04), and repeats the last
file as the concat demuxer requires. To encode it yourself:

```bash
ffmpeg -f concat -i frames/frames.txt out.mp4
```

## GIF

Encoded by FFmpeg with `palettegen` then `paletteuse`.

- `MaxColors` sets the palette size (**GIF-only**; default 256, raised to 4 when lower).
- `Framerate` and `PlaybackSpeed` apply.
- `Loop`/`LoopCount` apply (see [Loop behavior](#loop-behavior)).
- Always opaque: drawn on the theme background even with `TransparentBackground true`.

## MP4

Encoded by FFmpeg with `libx264` (H.264) at `yuv420p`. The frame is padded to even dimensions.

- `Framerate` and `PlaybackSpeed` apply.
- `Loop`/`LoopCount` have no effect.
- Always opaque: drawn on the theme background even with `TransparentBackground true`.

## WebM

Encoded by FFmpeg with `libvpx-vp9` (VP9) at `yuva420p`. The frame is padded to even dimensions.

- `Framerate` and `PlaybackSpeed` apply.
- `Loop`/`LoopCount` have no effect.
- `TransparentBackground true` gives a transparent video.

The exact arguments for GIF, MP4, and WebM are in the
[FFmpeg options reference](xref:docs.reference.ffmpeg-options).

MP4 and WebM cannot be embedded with `<VcrTape>`, which renders an `<img>`; reference them from your
own `<video>` element.

## Loop behavior

| Setting | SVG | GIF | MP4 / WebM / PNG / frames |
| --- | --- | --- | --- |
| `Loop true` (default) | Loops forever | Loops forever | No effect |
| `Loop false` | Plays once, then holds the final frame | Plays once, then holds the final frame | No effect |
| `LoopCount N` | Plays `N` times, then holds | Plays `N` times, then holds | No effect |
| `EndBuffer` | Final frame held this long before the loop restarts (default 1s) | Same | Final frame held this long (not PNG) |
| `LoopOffset` | Deprecated; has no effect. | Deprecated; has no effect. | Deprecated; has no effect. |

`LoopCount` overrides `Loop`.

<VcrTape src="../demos/loop-once.svg" />

The example above uses `Set Loop false`.

## Mode static

`Set Mode static` requires **every `Output` to be `.svg` or `.png`**. Any other target — `.gif`,
`.mp4`, `.webm`, a frame directory — is rejected before recording starts, by both `vcr validate`
and `vcr <tape>`.

| Output | Under `Mode static` |
| --- | --- |
| `.svg` | One static frame of the final screen, **always cropped to content** regardless of `Size` (`fit-height` with `Cols` set keeps the `Cols` width). |
| `.png` | The final frame at full grid size, the same as in `animated` mode. |

The recording runs the same way in both modes. `Mode static` supersedes the deprecated
`Set StaticOutput true`.

```tape
Output widget.svg
Set Mode static
Exec "dotnet --version"
```

See [how to build static widgets](xref:docs.how-to.static-widgets) for the full pattern.

## See also

- [How VCR# uses FFmpeg](xref:docs.reference.ffmpeg-options)
- [Produce multiple output formats](xref:docs.how-to.multiple-formats)
- [Make a recording transparent](xref:docs.how-to.transparency)
- [Configuration options reference](xref:docs.reference.configuration-options)

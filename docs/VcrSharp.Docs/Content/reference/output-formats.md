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
| `.gif` | Raster frames → FFmpeg `palettegen`/`paletteuse` | Yes | Not composited — see [Transparency](#transparency) | **Yes** | Yes |
| `.mp4` | Raster frames → FFmpeg `libx264` | Yes | Not composited — see [Transparency](#transparency) | **Yes** | Yes |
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

`Set TransparentBackground true` (and `vcr snap`/`vcr capture --transparent-background`) stops the
renderer from painting the theme background.

| Format | Result |
| --- | --- |
| `.svg` | Alpha — the background `<rect>` is omitted. |
| `.png` | Alpha — RGBA PNG. |
| directory (frames) | Alpha — each PNG frame is RGBA. |
| `.webm` | Alpha — VP9 encoded as `yuva420p`. WebM always uses `yuva420p`; the setting decides whether the frames it encodes have a background. |
| `.gif` | The frames reach FFmpeg without a background and nothing composites them onto the theme color. A test encode produced a GIF with a transparent background. |
| `.mp4` | The frames reach FFmpeg without a background and `yuv420p` has no alpha. A test encode with the `Default` theme (`#1e1e1e`) produced a near-black background (`#020202`). |

> [!IMPORTANT]
> Use `TransparentBackground true` with **SVG, PNG, frame directories, and WebM**. For **GIF and
> MP4**, keep `TransparentBackground false`: neither is given the theme background when the setting
> is on, and the result depends on the FFmpeg encoder.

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
| `grid` (default) | At least **1200×600 pixels**, growing to contain the terminal grid when it is larger. |
| `fit` | Cropped in both dimensions to the content. |
| `"fit-height"` (alias `fit-rows`) | Height cropped to content; full `Cols` width kept only when `Cols` is set explicitly. |

Quoting and spelling rules for `Size` are in the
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
- Keep `TransparentBackground false` (see [Transparency](#transparency)).

## MP4

Encoded by FFmpeg with `libx264` (H.264) at `yuv420p`. The frame is padded to even dimensions.

- `Framerate` and `PlaybackSpeed` apply.
- `Loop`/`LoopCount` have no effect.
- Keep `TransparentBackground false` (see [Transparency](#transparency)).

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
| `LoopOffset` | Accepted; currently has no effect. | Accepted; currently has no effect. | Accepted; currently has no effect. |

`LoopCount` overrides `Loop`.

<VcrTape src="../demos/loop-once.svg" />

The example above uses `Set Loop false`.

## Mode static

`Set Mode static` changes how **`.svg` outputs** are written and nothing else:

| Output | Under `Mode static` |
| --- | --- |
| `.svg` | One static frame of the final screen, **always cropped to content** regardless of `Size` (`fit-height` with `Cols` set keeps the `Cols` width). |
| `.png` | Unchanged — the final frame at full grid size. |
| `.gif`, `.mp4`, `.webm`, frame directory | Unchanged — encoded as animations. They are **not rejected**. |

The recording runs the same way in both modes. It supersedes the deprecated `Set StaticOutput true`.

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

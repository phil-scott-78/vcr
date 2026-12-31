---
title: "How VCR# Uses FFmpeg"
description: "When VCR# shells out to FFmpeg and the exact codec, pixel-format, and filter arguments it builds for GIF, MP4, and WebM"
uid: "docs.reference.ffmpeg-options"
order: 4400
---

VCR# renders every frame **in-process**: each captured grid snapshot is drawn directly to a fully
composited bitmap with SixLabors.ImageSharp and SixLabors.Fonts (CPU only).

FFmpeg is used only when an `Output` target is `.gif`, `.mp4`, or `.webm`. For those, VCR# writes the
frames as PNG files plus a `frames.txt` concat manifest to a temporary directory, runs the `ffmpeg`
binary on your `PATH` through the [FFMpegCore](https://github.com/rosenbjerg/FFMpegCore) wrapper, and
deletes the temporary directory afterward.

> [!IMPORTANT]
> FFmpeg is required **only** for `.gif`, `.mp4`, and `.webm` output. SVG, PNG, and frame-directory
> output never invoke it. The full per-format matrix is in
> [Output formats](xref:docs.reference.output-formats).

## When FFmpeg is checked

The default `vcr <tape>` command looks for `ffmpeg` on `PATH` before recording, and only if at least
one output (from the tape or from `-o`) ends in `.gif`, `.mp4`, or `.webm`. If it is missing, the
command exits with code 1 and:

```text
Error: Missing required dependencies:
  ✗ ffmpeg is not installed or not in PATH. Install from: https://ffmpeg.org/download.html
```

`vcr snap`, `vcr capture`, `vcr record`, and `vcr validate` never need FFmpeg.

## Input

All three formats read the same input:

```text
-f concat -safe 0 -i <temp>/frames.txt
```

`frames.txt` is an FFmpeg [concat-demuxer](https://ffmpeg.org/ffmpeg-formats.html#concat-1) manifest
listing each PNG with a `duration`.

- Frames come from event-driven capture: one frame per distinct screen state, not one per tick. A
  recording holds at most 6000 captured states.
- Leading blank frames and a trailing run of identical frames are trimmed before encoding.
- Each frame's duration is the time until the next frame, with a **minimum of 0.04 s**.
- The output file is overwritten if it exists.

## Codecs and pixel formats

| Format | Codec | Pixel format | Forced container |
|--------|-------|--------------|------------------|
| `.gif` | `palettegen` → `paletteuse` | palette of up to `MaxColors` colors | `-f gif` |
| `.mp4` | `libx264` (H.264) | `yuv420p` | `-f mp4` |
| `.webm` | `libvpx-vp9` (VP9) | `yuva420p` — **always**, whether or not `TransparentBackground` is set | `-f webm` |

No bitrate, CRF, or preset arguments are passed; FFmpeg's defaults for each encoder apply.

## Output arguments

### GIF

```text
-filter_complex "[0:v]fps=<Framerate>,setpts=PTS/<PlaybackSpeed>[s];[s]split[a][b];[a]palettegen=max_colors=<MaxColors>[p];[b][p]paletteuse"
-loop <gif-loop-arg>
-f gif
```

- **`max_colors`** is `MaxColors` (default 256), raised to 4 when lower — `palettegen` rejects
  smaller palettes, so `Set MaxColors 2` encodes with 4.
- **`-loop`** is derived from `Loop`/`LoopCount` (see [Looping](#looping)).

### MP4

```text
-vf "fps=<Framerate>,setpts=PTS/<PlaybackSpeed>,pad=ceil(iw/2)*2:ceil(ih/2)*2:0:0:color=<bg>"
-c:v libx264 -pix_fmt yuv420p
-f mp4
```

### WebM

```text
-vf "fps=<Framerate>,setpts=PTS/<PlaybackSpeed>,pad=ceil(iw/2)*2:ceil(ih/2)*2:0:0:color=<bg>"
-c:v libvpx-vp9 -pix_fmt yuva420p
-f webm
```

For MP4 and WebM, the `pad` term rounds the frame up to even dimensions, and `<bg>` is the theme's
background color. The padding strip (at most one pixel on the right and bottom) is that opaque color
even when `TransparentBackground` is `true`.

## How tape settings map to FFmpeg

| Setting | Effect on the FFmpeg run |
|---------|--------------------------|
| `Framerate` | The `fps=<Framerate>` filter term. No separate `-r` flag is passed. Default 50. |
| `PlaybackSpeed` | The `setpts=PTS/<PlaybackSpeed>` filter term — `2.0` plays twice as fast. A value `≤ 0` is replaced with `1.0`. Default 1.0. Applies to GIF/MP4/WebM only; SVG output ignores `PlaybackSpeed`. |
| `MaxColors` | GIF `palettegen` `max_colors`, raised to 4 when lower. **GIF only.** |
| `Loop` / `LoopCount` | The GIF `-loop` argument. No effect on MP4 or WebM. |
| `LoopOffset` | Accepted; currently has no effect. |
| `Theme` | Supplies `<bg>` for the MP4/WebM `pad` color (and the colors drawn into every frame). |
| `TransparentBackground` | Changes the PNG frames FFmpeg receives, not the arguments: frames are drawn without a background fill. See [Transparency](#transparency). |
| `Padding`, `FontSize`, `FontFamily`, `Cols`, `Rows` | Change the size and content of the PNG frames; no FFmpeg argument. |

None of these values is range-checked before being placed in the arguments. For every setting and
its default, see [Configuration options](xref:docs.reference.configuration-options).

## Transparency

With `Set TransparentBackground true`, the input frames are RGBA PNGs with a transparent background.
VCR# passes no arguments to control how each encoder treats that alpha, so the result is the
encoder's own behavior:

| Format | Result with `TransparentBackground true` |
|--------|------------------------------------------|
| `.webm` | Alpha is preserved (`yuva420p`). |
| `.gif` | Not composited onto the theme background. A test encode produced a GIF whose background pixels are transparent. |
| `.mp4` | Not composited onto the theme background. `yuv420p` has no alpha, and a test encode with the `Default` theme (`#1e1e1e`) produced a near-black background (`#020202`). |

For `.gif` and `.mp4`, keep `TransparentBackground false` so the theme background is drawn into
each frame.

## Looping

`Loop` and `LoopCount` resolve to the GIF `-loop` argument:

| Tape | `-loop` value | Result |
|------|---------------|--------|
| (default) `Loop true`, no `LoopCount` | `0` | Loops forever. |
| `Set Loop false` | `-1` | Plays once and holds the final frame. |
| `Set LoopCount 1` | `-1` | Plays once and holds. |
| `Set LoopCount N` (N > 1) | `N - 1` | Plays N times, then holds. |

GIF's `-loop` counts repeats after the first play, which is why `LoopCount N` maps to `N - 1`.
`LoopCount` overrides `Loop`.

```tape
Output demo.gif
Set MaxColors 128
Set Loop false        # play once and hold on the last frame
Type "echo hello"
Enter
```

## Error handling

If FFmpeg exits with an error, the exception from FFMpegCore ends the run: `vcr` prints
`Error: <message>` (followed by the inner exception's message, if any) and exits with code 1. VCR#
does not inspect FFmpeg exit codes or retry.

## External documentation

- [FFmpeg official documentation](https://ffmpeg.org/documentation.html)
- [FFMpegCore](https://github.com/rosenbjerg/FFMpegCore)
- [H.264 encoding guide](https://trac.ffmpeg.org/wiki/Encode/H.264)
- [VP9 encoding guide](https://trac.ffmpeg.org/wiki/Encode/VP9)
- [palettegen filter](https://ffmpeg.org/ffmpeg-filters.html#palettegen)

## See also

- [Output formats](xref:docs.reference.output-formats)
- [Produce multiple output formats](xref:docs.how-to.multiple-formats)
- [Configuration options](xref:docs.reference.configuration-options)

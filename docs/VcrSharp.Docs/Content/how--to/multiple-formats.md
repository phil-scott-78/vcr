---
title: "Generate Multiple Output Formats"
description: "Produce SVG, PNG, GIF, MP4, WebM, and frame-directory outputs from a single tape file"
uid: "docs.how-to.multiple-formats"
order: 2600
---

## Overview

Generate several output files from a single recording. VCR# records the terminal grid once and then writes
each declared `Output` in its own format — vector SVG, a single-frame PNG, a directory of raw PNG frames, or
animated raster/video (GIF, MP4, WebM). The format is chosen entirely by the **file extension**.

> [!NOTE]
> **SVG, PNG, and the frame directory need no external tools** — they are written entirely in-process.
> FFmpeg (on your `PATH`) is required **only** for `.gif`, `.mp4`, and `.webm`. SVG additionally needs no
> monospace font; every raster format does. See the [output formats reference](xref:docs.reference.output-formats)
> for the full matrix.

## Choosing a Format

| Extension | Writer | FFmpeg? | Font? | Best for |
|-----------|--------|---------|-------|----------|
| `.svg` | in-process | no | no | Docs, READMEs, embeds — scalable, searchable text, real alpha |
| `.png` | in-process | no | yes | A single still frame (the final state), real alpha |
| *(no extension)* | in-process | no | yes | Numbered PNG frames + `frames.txt` for your own pipeline |
| `.gif` | FFmpeg | yes | yes | Maximum compatibility (GitHub, email); palette-limited, needs an opaque background |
| `.mp4` | FFmpeg | yes | yes | Social media, presentations; small with good quality, needs an opaque background |
| `.webm` | FFmpeg | yes | yes | Web embedding; smallest files, **real transparency** |

> [!TIP]
> If you want output that works with zero extra installs, reach for **SVG** first — it needs neither FFmpeg
> nor a monospace font, and it embeds cleanly in Markdown.

> [!IMPORTANT]
> `Set TransparentBackground true` is only supported for SVG, PNG, the frame directory, and WebM. GIF and MP4
> do not composite onto the theme background, so a tape that also writes a `.gif` or `.mp4` should set
> `TransparentBackground false`. See [Transparent backgrounds](xref:docs.how-to.transparency).

## Generate Several Formats from One Tape

Add multiple `Output` commands to your tape. Put every `Set` before the first action command:

```tape
Set Cols 100
Set Rows 30

Output demo.svg
Output demo.png
Output demo.gif
Output demo.mp4
Output demo.webm

Type "echo 'Hello, World!'"
Enter
Wait
```

VCR# records once and writes all five files. The `.svg` and `.png` are produced with no external tools; the
`.gif`, `.mp4`, and `.webm` are encoded with FFmpeg. Here is the `.svg` from one such tape:

<VcrTape src="../demos/multiple-formats.svg" />

…and the `.gif` written from the same recording:

<VcrTape src="../demos/multiple-formats.gif" />

…and the `.png`, which is just the **final frame** as a single still (no animation):

<VcrTape src="../demos/multiple-formats.png" />

## Add Outputs from the CLI

Use the repeatable `--output` (`-o`) flag to add outputs without editing the tape:

```powershell
vcr demo.tape -o extra.mp4 -o extra.webm
```

CLI outputs are **appended** to the tape file's own `Output` targets — they do not replace them. See
[CLI overrides](xref:docs.how-to.cli-overrides) for how `-o` and `--set` combine.

## Write a Frame Directory for a Custom Pipeline

Give `Output` a path with **no extension** and VCR# writes a directory of numbered PNG frames plus a
`frames.txt` concat manifest — no FFmpeg, no encoding decisions made for you:

```tape
Set Cols 100
Set Rows 30

Output frames/

Type "echo 'Hello, World!'"
Enter
Wait
```

After recording, `frames/` contains the still frames (zero-based, five digits) and a manifest:

```
frames/
├── frame-00000.png
├── frame-00001.png
├── frame-00002.png
├── …
└── frames.txt
```

`frames.txt` is an FFmpeg `concat`-demuxer script: each frame's filename paired with the `duration` it should
hold, so the timing of the recording is preserved. Feed it to your own FFmpeg invocation to encode exactly how
you like:

```powershell
ffmpeg -f concat -safe 0 -i frames/frames.txt -vf "fps=50" out.mp4
```

Or hand the same frames to ImageMagick:

```powershell
magick -dispose previous (Get-ChildItem frames/frame-*.png | Sort-Object Name) out.gif
```

> [!NOTE]
> `frames.txt` lists bare file names (`frame-00000.png`), which FFmpeg resolves relative to the manifest
> itself. Keep the manifest next to the frames and point `-i` at it. A path with a hyphen must be quoted in
> the tape: `Output "build-frames/"`.

This route is for when the built-in encoders are not enough — custom filters, a different codec, two-pass
encoding, or stitching the frames into something else entirely.

## Tune the GIF

GIFs are limited to a 256-color palette, so smooth gradients can show visible **banding**. The `MaxColors`
setting controls the palette FFmpeg generates (GIF-only):

```tape
Set MaxColors 64        # Smaller palette, smaller file, more banding

Output demo.gif
```

A low `MaxColors` produces a smaller file at the cost of color fidelity. The banding below comes from a tight
palette on a gradient:

<VcrTape src="../demos/gradient-banding.gif" />

> [!CAUTION]
> `MaxColors` defaults to 256. Setting it very low saves bytes but exaggerates banding. At encode time the
> value is clamped to a **floor of 4**, because FFmpeg's `palettegen` rejects palettes smaller than 4 colors.

## Control Playback Speed and Frame Rate

Two settings shape the timing of the video formats:

- **`PlaybackSpeed`** — a playback-speed multiplier for GIF, MP4, and WebM (default `1.0`). `2.0` plays back
  twice as fast (a shorter, smaller file); `0.5` plays at half speed.
- **`Framerate`** — frames per second, default `50`. A lower frame rate yields a smaller file.

```tape
Set Framerate 30        # Fewer frames per second
Set PlaybackSpeed 1.5   # Faster playback, shorter video

Output demo.mp4
```

The GIF below was sped up with `PlaybackSpeed`:

<VcrTape src="../demos/playback-speed.gif" />

> [!NOTE]
> `Framerate` also acts as the quantization knob for animated SVG. The SVG is event-driven from captured
> frame deltas and then down-sampled to `Framerate`, keeping the last state in each window. `PlaybackSpeed`
> does not affect SVG.

## Example: Multiple Distribution Channels

Generate one format per audience from a single tape:

```tape
Set Cols 100
Set Rows 30
Set Theme "Dracula"

Output docs.svg             # Documentation embeds (no FFmpeg)
Output readme.gif           # GitHub README
Output social.mp4           # Social media
Output web.webm             # Website embedding (real transparency)

Type "dotnet --version"
Enter
Wait
```

Color-heavy output such as a chart is where the format choice shows most. As SVG it stays crisp at any
size with exact colors; a low-palette GIF of the same kind of content bands, as in the gradient under
[Tune the GIF](#tune-the-gif).

<VcrTape src="../demos/chart.svg" />

## Format-Specific Settings

- **`MaxColors`** — GIF only.
- **`PlaybackSpeed`** — GIF, MP4, and WebM only.
- **`Framerate`** — GIF, MP4, WebM, and the animated-SVG quantization rate.
- **`Size`, `SvgIntrinsicSize`, `SvgMetadata`** — SVG only.
- **`Padding`** — honored by both SVG and every raster format.

For the complete list, see the [configuration options reference](xref:docs.reference.configuration-options).
For codec details (libx264, libvpx-vp9, palettegen/paletteuse), see the
[FFmpeg options reference](xref:docs.reference.ffmpeg-options).

## See also

- [Output formats](xref:docs.reference.output-formats)
- [FFmpeg options](xref:docs.reference.ffmpeg-options)
- [Transparent backgrounds](xref:docs.how-to.transparency)

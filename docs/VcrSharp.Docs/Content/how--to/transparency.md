---
title: "Make Transparent Recordings"
description: "Render recordings with a transparent background so the page or compositing layer shows through"
uid: "docs.how-to.transparency"
order: 2350
---

## Overview

Turn off the terminal background so whatever is behind your recording — a docs page, a slide, a video
compositing layer — shows through. Set one option:

```tape
Set TransparentBackground true
```

The catch is that **not every output format can carry transparency.** SVG, PNG, the frame directory, and
WebM render with real transparency. GIF and MP4 cannot, so VCR# always renders them on the theme's
background color, whatever `TransparentBackground` says. Pick a format that matches what you need before
you record; the [output formats reference](xref:docs.reference.output-formats) has the full per-format
details.

## The Transparency Matrix

| Format | `TransparentBackground true` result |
|--------|-------------------------------------|
| **SVG** | Real alpha — no background rect is drawn |
| **PNG** | Real alpha |
| **Frames** (extension-less directory) | Real alpha (per-frame PNG) |
| **WebM** | Real alpha (libvpx-vp9, `yuva420p`) |
| **GIF** | Opaque — rendered on the theme background |
| **MP4** | Opaque — rendered on the theme background (libx264, `yuv420p`) |

> [!NOTE]
> `Set TransparentBackground true` does no harm to a `.gif` or `.mp4` output: those are painted on the
> theme's background color so they look the same as with the setting off. If you need a moving recording
> with transparency, use **WebM**.

## See It Through the Page

Both images below were recorded with `Set TransparentBackground true`. Because the page background shows
straight through them, they read differently in light and dark mode — there is no opaque box behind the
text. The first is an SVG, the second a PNG; both keep their alpha:

<VcrTape src="../demos/transparent.svg" />

<VcrTape src="../demos/transparent.png" />

If you composited these over a colored panel, only the glyphs and any explicitly colored cells would paint;
everything else would stay see-through.

## Make a Transparent SVG or PNG

SVG is the simplest path — it keeps real alpha, needs no FFmpeg, and needs no installed font:

```tape
Set TransparentBackground true
Set Theme "Dracula"

Output demo.svg     # transparent
Output demo.png     # transparent (needs a monospace font)

Type "echo 'see through me'"
Enter
Wait
```

The text colors still come from the theme; only the background is dropped. PNG behaves the same way but,
like all raster formats, needs a monospace system font installed.

## Make a Transparent Video

Only **WebM** carries an alpha channel. Declare a `.webm` output (FFmpeg required) and the same
`TransparentBackground` setting. You can list an `.mp4` next to it as an opaque fallback:

```tape
Set TransparentBackground true

Output demo.webm    # real transparency (libvpx-vp9, yuva420p)
Output demo.mp4     # opaque, on the theme background

Type "echo 'alpha video'"
Enter
Wait
```

The WebM keeps its alpha and can be layered over any background in a web page (in an HTML `<video>`
element) or a video editor. The MP4 from the same tape is the same recording on the theme's background.

> [!TIP]
> WebM transparency is well supported in modern browsers but not in every video player or editor. If a
> target tool can't render alpha WebM, fall back to PNG/SVG for stills or use the opaque MP4.

## Why GIF and MP4 Are Opaque

H.264 (`yuv420p`) MP4 has no alpha channel at all, and GIF has only on/off transparency per pixel, so
neither can carry a smooth transparent background. Rather than produce a broken file, VCR# paints the
theme's background behind every frame for these two formats. See the
[output formats reference](xref:docs.reference.output-formats) for the full per-format behavior and the
[FFmpeg options](xref:docs.reference.ffmpeg-options) VCR# uses for each codec.

## Pick the Right Format

- **Embedding in a docs page or README, or compositing a still** → SVG (lightest, no FFmpeg, no font) or
  PNG.
- **A moving recording that must show through its background** → WebM.
- **Maximum compatibility and you don't need transparency** → GIF or MP4. They are always opaque, so pick a
  `Theme` whose background suits the page.

## See also

- [Output formats reference](xref:docs.reference.output-formats)
- [How to generate multiple output formats](xref:docs.how-to.multiple-formats)
- [How to control fonts and padding](xref:docs.how-to.raster-styling)
- [How to choose and apply themes](xref:docs.how-to.themes)

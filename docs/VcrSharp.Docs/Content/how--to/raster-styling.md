---
title: "How to Control Fonts and Padding (Raster vs SVG)"
description: "Set the font, font size, and padding for GIF, MP4, WebM, PNG, and SVG output — and understand why a raster file bakes the font in while an SVG only names it"
uid: "docs.how-to.raster-styling"
order: 2560
---

## Overview

Three settings shape the type and spacing of every output format — the raster pipeline (GIF, MP4, WebM,
PNG, and the frame directory) and the SVG pipeline alike: `FontFamily`, `FontSize`, and `Padding`.
`FontSize` and `Padding` behave the same in both. `FontFamily` does not, and that difference is the one
gotcha worth memorizing: the raster path **loads** a real font and bakes its glyphs into the pixels, while
SVG only **names** the font and leaves resolution to whatever viewer opens the file.

## The settings

| Setting | Effect | Default |
|---------|--------|---------|
| `FontFamily` | The monospace font name | `monospace` |
| `FontSize` | Glyph size in pixels. Each cell is `FontSize × 0.6` wide and `FontSize × 1.2` tall. | `22` |
| `Padding` | Space in pixels between the terminal grid and the edge of the image, on all four sides | `0` |

```tape
Set FontFamily "Cascadia Code"
Set FontSize 24
Set Padding 16

Output styled.png

Type "ls -la"
Enter
Wait
```

> [!NOTE]
> `Set LetterSpacing` and `Set LineHeight` are deprecated. They still parse, but they have no effect in any
> output format and print a warning such as `'Set LetterSpacing' is deprecated — it has no effect; the cell
> width is fixed by FontSize.` Cell spacing is derived from `FontSize` alone.

## The FontFamily gotcha: raster loads, SVG names

- **The raster path (GIF/MP4/WebM/PNG/frames) _loads_ a font.** VCR# looks up `FontFamily` among the
  installed system fonts and rasterizes glyphs from it. If that name is not installed — including the
  default generic name `monospace`, which usually matches nothing — VCR# **silently falls back** through
  Cascadia Mono, Cascadia Code, Consolas, Courier New, and DejaVu Sans Mono, and after those to the first
  font installed on the system, whatever it is. There is no warning. The raster renderer only fails, with
  an actionable error, when the machine has no fonts installed at all.
- **The SVG path only _names_ the font.** The SVG writes your `FontFamily` into its CSS as text and embeds
  no glyph outlines for the type. The font is resolved by whatever **viewer** opens the SVG; if that viewer
  lacks the font, it falls back to its own default. SVG output needs no installed font at all.

The recording below is rendered to **both** an SVG and a GIF with the same `FontFamily`. Because the SVG
only names the font, what you see in it depends on the fonts available where you are reading this page:

<VcrTape src="../demos/font-compare.svg" />

Here is the **same recording** as a GIF. The raster path baked the font into the pixels on the machine
that rendered it, so it looks the same everywhere, regardless of the fonts on your machine:

<VcrTape src="../demos/font-compare.gif" />

> [!CAUTION]
> A misspelled or missing `FontFamily` does not fail a raster render — it quietly renders in a fallback
> font, and two machines with different fonts installed can produce different-looking GIFs from the same
> tape. If a raster output looks wrong, check that the named font is installed on the machine doing the
> rendering. For repeatable results, pick a font you know is on every machine that runs the tape.

### Box, block, and powerline glyphs

SVG and raster differ here too:

- **SVG** emits box-drawing characters, block elements, and powerline separators as **vector paths**, so
  they render the same no matter which font the viewer has.
- **Raster** draws those characters from the loaded font like any other glyph, so the font must contain
  them. The one exception is the full block (`█`), which is filled as a solid cell so bar charts tile
  without seams.

If a raster output shows missing-glyph boxes in a table border or a powerline prompt, switch `FontFamily`
to an installed font that covers those characters.

## Padding

`Padding` adds the same number of pixels on every side of the grid, in both pipelines. It is the only
box-spacing setting there is: the image is the terminal grid plus padding, with no window frame or margin.

```tape
Set Padding 20
```

With `Set TransparentBackground true` the padding area is transparent along with the rest of the
background in the formats that support transparency (see [transparency](xref:docs.how-to.transparency)).

## SVG-only settings

With the default `Size grid`, an SVG is the same size as the raster outputs: `Cols` × `Rows` cells plus
padding. `Size fit` / `fit-height`, `SvgIntrinsicSize`, and `SvgMetadata` affect SVG output only; the raster
formats ignore them. See
[Build static SVG widgets](xref:docs.how-to.static-widgets) for how to use them, and the
[configuration options reference](xref:docs.reference.configuration-options) for the full per-setting
breakdown.

## See also

- [Configuration options reference](xref:docs.reference.configuration-options)
- [How to generate multiple output formats](xref:docs.how-to.multiple-formats)
- [How to use themes](xref:docs.how-to.themes)
- [Output formats reference](xref:docs.reference.output-formats)

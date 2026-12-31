---
title: "Build Static SVG Widgets for Embedding"
description: "Render one settled, no-echo frame as a self-contained SVG sized and tagged for clean embedding in docs and web pages"
uid: "docs.how-to.static-widgets"
order: 2450
---

## Overview

A static widget is a single, settled frame of a command's output rendered to an SVG you can drop straight
into a docs page or web layout. There is no typing animation and no command echo — just the finished result,
cropped to size and tagged with the metadata a layout needs.

This guide covers the settings that make that happen: `Mode static`, the three `Size` values
(`grid` / `fit` / `fit-height`), `SvgIntrinsicSize` and `SvgMetadata`, `Padding`, and `DisableCursor` —
plus `Loop` / `LoopCount` for the related case of an animation that plays once and then holds.

> [!TIP]
> If you only want a quick one-off screenshot with no tape file, reach for
> [`vcr snap`](xref:docs.how-to.quick-capture) instead — it produces a fit-to-content static SVG from a
> single command. This page is for the case where you want a reusable, version-controlled tape that emits
> a precisely sized widget.

## Emit one settled frame with `Mode static`

`Set Mode static` switches off the animation for SVG output. VCR# runs your `Exec` command, waits for the
output to settle, and writes each `.svg` `Output` as exactly **one** frame, cropped to its content — with no
command line echoed into the frame.

```tape
Set Mode static
Set Theme "One Dark"

Exec "dotnet --version"

Output version.svg
```

A few rules that follow from `static` mode:

- **Pair it with `Exec`, not `Type`.** Because there is no animation, you want the command to run as the
  shell's hidden foreground process so the launch line is never echoed. See
  [Exec vs Type](xref:docs.tutorials.exec-commands).
- **Every `Output` must be `.svg` or `.png`.** A static tape with a `.gif`, `.mp4`, `.webm`, or
  frame-directory `Output` fails — both in [`vcr validate`](xref:docs.reference.cli-commands) and when you
  record — with `Mode static (StaticOutput) requires .svg or .png output files`.
- **Cropping applies to `.svg` only.** A `.png` `Output` is a single frame of the full grid (not cropped),
  and needs a monospace font installed. See [output formats](xref:docs.reference.output-formats).
- `Mode static` supersedes the deprecated `Set StaticOutput true`. The old boolean still parses (with a
  warning) so [`vcr migrate`](xref:docs.how-to.migrate) can read legacy tapes, but write `Mode` in new tapes.

<VcrTape src="../demos/doc-widget.svg" />

> [!NOTE]
> `Mode` defaults to `animated`. You only need `Set Mode static` for the still-frame widget workflow on
> this page. For the broader picture of building a documentation widget end-to-end, see
> [Build a doc widget](xref:docs.tutorials.build-a-doc-widget).

## Size the canvas: `grid` vs `fit` vs `fit-height`

`Set Size` controls the SVG canvas. It is an **SVG-only** setting — the raster and video paths ignore it.

| Value | What it does |
|---|---|
| `grid` (default) | The canvas is the terminal grid: `Cols` × `Rows` cells (80 × 24 when unset) plus `Padding` — the same size as a PNG or GIF of the tape. Blank rows below the output are kept. The canvas grows only if content is wider than the grid. |
| `fit` | Crops **both** dimensions to the measured content extent. |
| `fit-height` (alias `fit-rows`) | Crops **height** to content but keeps the full `Cols` width. Needs an explicit `Set Cols`. |

> [!IMPORTANT]
> `Size` interacts with `Mode`. In **`Mode static`** a `.svg` frame is **always cropped to content**, so
> `grid` and `fit` come out identical there and only `fit-height` changes anything (it keeps the full `Cols`
> width). The `grid`-vs-`fit` contrast below is therefore shown with **`Mode animated`**.

> [!IMPORTANT]
> `fit-height` keeps the grid width only when the tape (or its preset) sets `Cols` explicitly. Without a
> `Set Cols`, it crops both dimensions exactly like `fit`.

`grid` gives you a fixed-size terminal window — predictable, but padded with empty rows when the command
prints only a few lines:

<VcrTape src="../demos/size-grid.svg" />

`fit` tightens the box to the exact content on both axes — ideal for a compact inline badge:

<VcrTape src="../demos/size-fit.svg" />

`fit-height` trims the empty rows but holds the width at the `Cols` you set. This is the one to use when you lay several
widgets side by side: because every SVG keeps the same width, they all scale to a **uniform apparent font
size** in a row, instead of a short one ballooning larger than a wide one:

<VcrTape src="../demos/size-fit-height.svg" />

### Spelling `fit-height`

The value can be written with or without quotes, and separators are normalized away, so `fit-height`,
`fit_height`, and `fitheight` are the same value (`fit-rows` is an alias):

```tape
Set Cols 60
Set Size fit-height
```

> [!TIP]
> Anything starting with `fit` enables fit-to-content; the exact suffix is **typo-linted** — a misspelling
> like `Set Size fitwidth` emits a warning rather than failing the build, and still turns on fitting. Stick
> to the documented spellings to avoid the warning. The full value table lives in the
> [configuration options reference](xref:docs.reference.configuration-options).

## Control the embedded dimensions with `SvgIntrinsicSize` and `SvgMetadata`

Two SVG-only toggles shape how the file behaves once it lands in a page. Both default to **on**.

- **`SvgIntrinsicSize`** writes explicit `width` and `height` attributes on the root `<svg>`. With them, a
  browser reserves the right box before the SVG paints (no layout shift) and an `<img>` renders at a sensible
  intrinsic size. Set it `false` to emit a `viewBox`-only SVG that stretches to whatever its container gives
  it — handy for fully responsive layouts.

- **`SvgMetadata`** emits `data-*` attributes on the root element — `data-cols`, `data-rows`,
  `data-font-size`, `data-cell-width`, `data-cell-height`, and `data-padding` — so downstream tooling can
  compute the widget's exact display size. Set it `false` for the leanest possible file.

```tape
Set Mode static
Set Cols 80                  # fit-height keeps this width
Set Size fit-height
Set SvgIntrinsicSize true    # explicit width/height (default)
Set SvgMetadata true         # data-* attributes (default)

Exec "git status --short"

Output status.svg
```

## Reveal once and hold: `Loop` and `LoopCount`

`Mode static` is the right tool for a *still* frame. If you instead want the output to **animate in once
and then stay put** — a typing reveal that doesn't loop forever in a docs page — keep `Mode animated` and use
the finite-reveal controls. Both apply to animated SVG and to GIF output.

`Set Loop false` plays the captured frames once and then holds the final state indefinitely:

```tape
Set Loop false

Type "echo 'plays once, then holds'"
Enter
Wait

Output loop-once.svg
```

<VcrTape src="../demos/loop-once.svg" />

`Set LoopCount N` repeats the reveal a fixed number of times before holding the last frame:

```tape
Set LoopCount 2

Type "echo 'plays twice, then holds'"
Enter
Wait

Output loop-count.svg
```

<VcrTape src="../demos/loop-count.svg" />

> [!NOTE]
> `Loop` defaults to `true` (infinite). `LoopCount` implies a finite loop and takes precedence over `Loop`.
> In `Mode static` an SVG is a single frame, so looping is moot.

## Add padding

`Padding` is the gap in pixels between the text and the edge of the image (default `0`). It is the only
box-spacing setting there is, and it is added outside the cropped content, so a `fit` widget keeps its
breathing room.

```tape
Set Padding 20
```

For how fonts behave differently between SVG and raster output, see
[controlling fonts and padding](xref:docs.how-to.raster-styling).

## Drop the cursor

A blinking (or, in a still frame, a parked) cursor block is rarely what you want in a static widget. Turn it
off:

```tape
Set DisableCursor true
```

## A complete widget tape

Putting the pieces together — a tightly cropped, no-echo, no-cursor SVG badge ready to embed:

```tape
Set Mode static
Set Cols 60
Set Size fit-height
Set Theme "One Dark"
Set Padding 16
Set DisableCursor true

Exec "dotnet --version"

Output assets/version-badge.svg
```

Validate it — this checks the syntax and the settings, including the static-mode output rule — then render it:

```powershell
vcr validate version.tape
vcr version.tape
```

> [!TIP]
> To stamp out the same widget in several themes, drive one tape with
> [CLI overrides](xref:docs.how-to.cli-overrides) — `--set` swaps a setting and `-o` redirects the output.
> (`--set` only overrides `Set` settings such as `Theme`; the `Exec` command itself lives in the tape.)
>
> ```powershell
> foreach ($theme in 'One Dark', 'Dracula', 'Nord') {
>   vcr version.tape --set "Theme=$theme" -o "version-badge-$($theme -replace ' ','-').svg"
> }
> ```

## See also

- [Build a doc widget](xref:docs.tutorials.build-a-doc-widget) — the end-to-end tutorial this how-to distills.
- [Configuration options reference](xref:docs.reference.configuration-options) — every setting, default, and value.
- [Output formats](xref:docs.reference.output-formats) — what each extension renders, and the transparency matrix.

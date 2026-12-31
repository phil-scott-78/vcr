---
title: "Build a Doc Widget"
description: "Author a crisp single-frame SVG of a command's table output that you can embed straight into your docs."
uid: "docs.tutorials.build-a-doc-widget"
order: 1300
---

In this tutorial you'll author a *doc widget*: a single, still SVG of a command's finished table output that you can
drop straight into a documentation page. There's no animation, no command echo, and no wasted whitespace — just a
clean picture of real command output, cropped tight to its content.

By the end you'll have an SVG of this kind:

<VcrTape src="../demos/doc-widget.svg" />

(The figure above comes from a small sample program that prints a colorized, bordered table. The command you'll use
prints a plainer table, so yours will look simpler — the technique is the same.)

This is the natural next step after recording animated demos. Instead of a playback you embed a finished image, which
is exactly what you want for an inline figure in a README or a docs page. It takes about ten minutes.

## Prerequisites

You should be comfortable running a tape — work through [Getting Started](xref:docs.tutorials.getting-started) first if
you haven't. You'll also need a command that prints a table. This tutorial uses `dotnet tool list -g`, which lists
your global .NET tools — including `vcr` itself — and works from any folder. Any command that prints a table to the
terminal works.

> [!NOTE]
> A doc widget is SVG, so it needs **no FFmpeg**, and VCR# draws box-drawing glyphs itself rather than relying on a
> font. All you need is the `vcr` tool.

## Step 1: Run the command with Exec

The whole point of a doc widget is that it shows *real* output, not typed characters. So you'll use `Exec`, which runs
a real command as the shell's hidden foreground process. The launch line is never echoed — only the program's output
appears.

Create a file named `table.tape`:

```tape
Output table.svg

Set Theme "Catppuccin Mocha"
Set Cols 72
Set Rows 16

Exec "dotnet tool list -g"
```

Run it:

```powershell
vcr table.tape
```

Open `table.svg`. You'll see the table — but it's an animation that plays the output appearing, sitting inside a full
72×16 terminal with blank rows below the table. That's the default `animated` mode and the default `grid` size. Both
are wrong for a still figure. You'll fix them next.

> [!TIP]
> After the last tape command, VCR# waits for the output to go quiet before it writes the file, and an animated
> recording holds its final frame for a second, so you don't need a trailing `Sleep` just to "hold" the result. See
> [How capture decides a recording is finished](xref:docs.explanation.capture-finishes).

## Step 2: Freeze it with Mode static

`Set Mode static` turns an `.svg` output into exactly **one** frame of the settled output — no animation. Add it near
the top of `table.tape`:

```tape
Output table.svg

Set Mode static
Set Theme "Catppuccin Mocha"
Set Cols 72
Set Rows 16

Exec "dotnet tool list -g"
```

Run `vcr table.tape` again and open the SVG. Now it's a single still frame of the final output — and the blank rows
and columns are gone, because a static SVG is always cropped to its content.

> [!IMPORTANT]
> In `static` mode every `Output` must be `.svg` or `.png` — those are the single-frame formats. A `.gif`, `.mp4`,
> or `.webm` Output is rejected before the recording starts, by both `vcr validate` and `vcr`. Here you're writing
> `.svg`, so you're fine.

## Step 3: Know what the crop does

You didn't have to ask for the crop: in `static` mode the SVG is sized to the measured content, whatever `Cols` and
`Rows` you set. That makes the grid size a *maximum* rather than a canvas — over-provision `Rows` so long output
isn't scrolled off the top, and the blank remainder is trimmed for you.

The `Size` setting controls the same crop, and it matters in two cases:

- **Animated SVG.** An animated recording keeps the full grid unless you add `Set Size fit`, which crops the canvas
  to the content in both dimensions.
- **A row of widgets at one width.** `Set Size fit-height` crops only the height and keeps the full grid width, so
  several widgets scale to the same apparent font size when they are displayed side by side. It keeps the width only
  when the tape sets `Cols` explicitly. See
  [Size](xref:docs.reference.configuration-options).

Here is the first case — an *animated* capture of a table with `Set Size fit`, where the canvas hugs the table
instead of showing a full grid:

<VcrTape src="../demos/size-fit.svg" />

`Size` is an SVG-only setting; it has no meaning for raster formats. Your widget needs neither case, so leave `Size`
out of `table.tape`.

## Step 4: Polish with Padding and DisableCursor

Two finishing touches make the widget look intentional.

First, a cropped SVG sits flush against its edges, which can look cramped inline. `Set Padding` adds breathing room,
in pixels, around the content.

Second, the captured frame may show the cursor parked after the output. For a still figure you usually don't want
it, so turn it off with `Set DisableCursor true`.

```tape
Output table.svg

Set Mode static
Set Theme "Catppuccin Mocha"
Set Cols 72
Set Rows 16
Set Padding 16
Set DisableCursor true

Exec "dotnet tool list -g"
```

Run `vcr table.tape` one more time. You now have a tidy, padded, cursor-free still.

## Step 5: Embed it

`table.svg` is an ordinary image file. Copy it next to your documentation and reference it the way you would any
image. In Markdown:

```text
![Installed .NET tools](table.svg)
```

Or in HTML:

```text
<img src="table.svg" alt="Installed .NET tools" />
```

Because your widget is SVG, it scales crisply at any size, and box-drawing glyphs are drawn as paths, so a bordered
table keeps solid borders whatever fonts the reader has. The text itself is drawn in the reader's monospace font.

> [!NOTE]
> The still figures on this site, such as the one at the top of this page, are produced this way: a static SVG
> generated from a tape. The site then wraps each image in its own terminal-window frame.

## What you built

You authored an embeddable figure instead of a playback:

- `Exec` — real command output, not simulated typing, with no command echo.
- `Set Mode static` — one settled frame, cropped tight to the content.
- `Set Padding` and `Set DisableCursor true` — a polished, intentional look.

## Complete tape

```tape
Output table.svg

Set Mode static
Set Theme "Catppuccin Mocha"
Set Cols 72
Set Rows 16
Set Padding 16
Set DisableCursor true

Exec "dotnet tool list -g"
```

## See also

- [Build static widgets](xref:docs.how-to.static-widgets) — more recipes for one-shot SVG figures.
- [Configuration options](xref:docs.reference.configuration-options) — every `Set`, including `Mode`, `Size`, and `Padding`.
- [Take screenshots](xref:docs.how-to.screenshots) — capture a frame mid-recording instead of a whole static tape.

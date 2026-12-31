---
title: "How VCR# Renders a Terminal Without a Browser"
description: "Why VCR# dropped the browser and now drives a real shell over an in-process PTY into a from-scratch VT500 engine"
uid: "docs.explanation.browserless-engine"
order: 3050
---

## A tool that used to start a browser

Before the rewrite, VCR# recorded terminals by automating a web browser. It started a terminal server,
pointed a headless Chromium instance at it through Playwright, let xterm.js draw the shell's output into
a web page, and took screenshots of that page frame by frame. That worked, but rendering a few kilobytes
of terminal text meant installing a terminal server, downloading a browser, and keeping a full rendering
engine alive for the length of the recording.

VCR# is now **browserless**. There is no terminal server, Playwright, Chromium, xterm.js, or WebSocket
anywhere in the pipeline. The work that used to span three processes and a browser happens inside the
`vcr` process. This page explains what replaced the browser and why the browser could be removed.

## The pipeline, end to end

VCR# records in three stages, all in-process:

1. **A real shell over a pseudo-terminal.** VCR# launches your shell (pwsh, bash, cmd, zsh, and so on)
   and connects it to a pseudo-terminal it owns. The shell sees a normal interactive terminal, so
   prompts, colors, TUI apps, and cursor movement behave as they do in your own session.
2. **A VT500 engine parses the output.** As the shell writes bytes, a terminal emulator called
   `VtScreen` consumes them and maintains a **cell grid**: a rectangle of cells, each with a character
   and its styling (color, bold, underline, and so on), plus a cursor and scrollback. Every terminal
   keeps this model.
3. **The renderers draw the grid.** Whenever the grid changes, VCR# snapshots it and hands the snapshot
   to a renderer. The SVG renderer turns the grid into text and vector paths; the raster renderer turns
   it into a bitmap that FFmpeg can encode into a GIF, MP4, or WebM.

## The grid was always the input

In the browser-based design, xterm.js parsed the shell's output into a cell grid and drew that grid, and
the screenshot captured the drawing. The cell grid was the only information that reached the output. The
browser, the terminal server, and the network hop between them were a way of producing it. An engine that
builds the same grid in-process can feed the renderers directly, and that is how VCR# works now.

## Why the VT engine is the hard part

Parsing shell output into a grid is the problem a terminal emulator exists to solve. Terminal output is a
stream of text interleaved with escape sequences that move the cursor, set colors, switch to an alternate
screen, define scroll regions, and draw box characters. A small parsing error makes the rendered frame
differ from what a real terminal would have shown.

`VtScreen`, the public type of the standalone `VcrSharp.Terminal` library, is built around the **Paul
Williams VT500 parser state machine**. The state machine (Ground, Escape, CSI, OSC, DCS, and the rest)
defines, for every byte, which state the parser is in and what to do next. It is the standard way to
dispatch a terminal byte stream, and it handles cases that ad-hoc string matching gets wrong. On top of
it the engine implements:

- SGR styling: bold, dim, italic, underline (including styled and colored underlines), reverse, conceal,
  strike, overline, blink, and 16/256/truecolor
- DEC private modes, the alternate screen, and scroll regions
- line editing, tab stops, and cursor save and restore
- content-preserving resize
- UTF-8 with grapheme and emoji widths (ZWJ sequences, skin-tone modifiers, variation selectors,
  combining marks)
- DEC line-drawing

All of these appear in ordinary terminal output. A prompt theme uses truecolor SGR, a TUI uses the
alternate screen and scroll regions, and an emoji in a commit message needs the right width or everything
after it shifts.

The demo below shows the SGR attributes rendered to SVG: reverse, dim, strikethrough, overline,
underline, and conceal, plus the bold/italic combinations. Each attribute was parsed from the shell's
byte stream and drawn from the cell grid.

<VcrTape src="../demos/sgr-styles.svg" />

### Glyphs drawn as paths

Prompts and TUIs draw frames, separators, and bars with box-drawing, block-element, and powerline glyphs,
and a viewer may not have a font that covers those code points. The SVG renderer does not depend on one.
When a cell holds one of those glyphs, the renderer **draws it as a vector path** computed from the
cell's geometry, so line segments, corners, shaded blocks, and powerline arrows join into solid borders
and bars in any font. Ordinary text characters still use the named font family.

The separators and branch symbol of a powerline prompt therefore render the same whether or not the
machine viewing the SVG has a patched Nerd Font installed:

<VcrTape src="../demos/powerline.svg" />

## Conformance and scope

`VtScreen` is conformance-tested against a **vendored copy of the libvterm corpus**, the test suite from
neovim's terminal library, used under its MIT license. The corpus is a set of `.test` files, each
asserting what the grid should contain after a given byte stream.

The test run regenerates a scoreboard, `docs/vt-conformance-scoreboard.md` in the repository, with the
current count of corpus files and the share of grid-observable assertions that pass. Those figures change
as assertions are enabled, so check the scoreboard for current numbers. The **zero-crashes** guarantee
does not change: a fuzz gate requires the engine to survive any input, because real shells and broken
programs emit malformed byte sequences. The largest remaining gap is **true reflow on resize**
(re-wrapping existing content when the column count changes), which is deferred on purpose.

The deferral follows from the engine's scope: **VCR# aims to match the behavior needed for playback
rendering. It is not a daily-driver terminal emulator.** A terminal you use all day has to handle decades
of edge cases that rarely appear in a short, scripted demo. VCR# targets the documented and
source-confirmed behavior that shows up when you record a tape, and the scoreboard records which
behaviors it renders faithfully today.

## Frame capture

Capture is **event-driven**: a drain thread snapshots the grid after every chunk of bytes the shell
writes and keeps each snapshot that differs from the last. A sampler running on a timer could land
between two transient TUI states and miss one. Input is paced to match, so an interactive app has time to
redraw between key presses.
[How capture decides a recording is finished](xref:docs.explanation.capture-finishes) covers the capture
loop, input pacing, how the end of a recording is detected, and how the captured frames are resampled for
each output format.

## What you need to install

Without the browser, VCR# has fewer requirements:

- **No terminal server or browser.** The engine needs only the .NET tool.
- **SVG output needs nothing external.** The SVG renderer emits text and draws box, block, and powerline
  glyphs as vector paths, so it needs neither FFmpeg nor a font on the machine that renders it. The
  viewer draws the text in its own monospace font. This is why the documentation uses SVG in first-run
  examples.
- **FFmpeg is the only external binary.** Only the animated raster formats (`.gif`, `.mp4`, and `.webm`)
  need it. SVG, PNG, and frame-directory output are produced in-process. See the
  [FFmpeg options reference](xref:docs.reference.ffmpeg-options) for which formats need it.

> [!NOTE]
> If you have older tapes or docs that mention starting a browser, a terminal server, or a "startup
> script," they predate the rewrite. None of those mechanisms exist anymore. The shell, the engine, and
> the renderers all run inside `vcr`.

## Platform differences

Almost none of the pipeline is platform-specific. Everything above the pseudo-terminal (the VT500 engine,
the cell grid, both renderers, the command loop, and frame capture) is the same code on Windows, Linux,
and macOS. Only the creation of the pseudo-terminal and the raw-console setup differ per operating
system:

- **Windows** uses **ConPTY** (the pseudo-console available since Windows 10 1809) and defaults to pwsh.
- **Linux and macOS** use `posix_openpt` plus `posix_spawn` and default to bash. (A managed `fork`/`exec`
  would be unsafe in a multithreaded CLR.)

Keeping the platform-specific code this small means a tape renders the same everywhere, and an engine bug
reproduces on every platform.

## See also

- [How capture decides a recording is finished](xref:docs.explanation.capture-finishes): how the
  event-driven capture decides output has settled and the recording is done.
- [Output formats](xref:docs.reference.output-formats): which formats are produced in-process (SVG, PNG,
  frames) and which need FFmpeg (GIF, MP4, WebM), with the transparency matrix.
- [How interactive recording works](xref:docs.explanation.interactive-recording): the same pipeline run
  in reverse, capturing your keystrokes to author a tape instead of playing one back.
- [Configuration options](xref:docs.reference.configuration-options): every `Set` setting, including the
  timing values (`InactivityTimeout`, `MaxWaitForInactivity`, `EndBuffer`) that decide how a recording ends.

---
title: "How VCR# Renders a Terminal Without a Browser"
description: "Why VCR# dropped the browser entirely and now drives a real shell over an in-process PTY into a from-scratch VT500 engine"
uid: "docs.explanation.browserless-engine"
order: 3050
---

## A tool that used to start a browser

For most of its life, VCR# recorded terminals by automating a web browser. It started a terminal
server, pointed a headless Chromium instance at it through Playwright, let xterm.js draw the shell's
output into a web page, and then took screenshots of that page frame by frame. It worked, but the cost
was enormous: to render a few kilobytes of terminal text you had to install a terminal server, download
a browser, and keep an entire rendering engine alive for the duration of the recording.

The rewrite threw all of that away. VCR# is now **browserless**. There is no terminal server, no
Playwright, no Chromium, no xterm.js, and no WebSocket anywhere in the pipeline. Everything that used to
happen across three processes and a browser now happens inside the `vcr` process itself. This page tells
the story of why that change was possible — and why, in hindsight, the browser was never really needed.

## The pipeline, end to end

What VCR# does today is conceptually simpler than what it replaced. There are three stages, and they all
run in-process:

1. **A real shell over an in-process pseudo-terminal.** VCR# launches your actual shell — pwsh, bash,
   cmd, zsh, whatever — and connects it to a pseudo-terminal it owns. The shell believes it is talking to
   a normal interactive terminal, so it behaves exactly as it would in your own session: colored prompts,
   TUI apps, cursor movement, the works.
2. **A from-scratch VT500 engine parses the output.** As the shell writes bytes, a terminal emulator
   called `VtScreen` consumes them and maintains a **cell grid** — the same model every terminal keeps:
   a rectangle of cells, each with a character and its styling (color, bold, underline, and so on), plus
   a cursor and the usual scrollback machinery.
3. **The renderers draw the grid.** Whenever the grid changes, VCR# snapshots it and hands it to a
   renderer. The SVG renderer turns the grid into text and vector paths; the raster renderer turns it
   into a bitmap that FFmpeg can encode into a GIF, MP4, or WebM.

That is the whole machine. Bytes flow out of the shell, become a grid, and the grid becomes pixels or
SVG.

## The insight: the grid was always the input

Here is the realization that made the rewrite possible. When VCR# drove a browser, what was xterm.js
actually doing? It was parsing the shell's output into a cell grid and drawing that grid. The browser was
an elaborate, heavyweight way to get from terminal bytes to a grid of styled cells — and a grid of styled
cells was the only thing the screenshot ever captured.

In other words, **the cell grid was always the real input to the renderers.** The browser was a detour.
Once you have your own terminal engine that produces the same grid, you can render straight from it and
skip the browser, the terminal server, and the network hop between them entirely. That is exactly what
VCR# now does.

## Why writing a VT engine is the hard part

The catch, of course, is that "parse the shell's output into a grid" is precisely the difficult problem
that a terminal emulator exists to solve. Terminal output is not plain text. It is a stream interleaved
with escape sequences that move the cursor, set colors, switch to an alternate screen, define scroll
regions, draw box characters, and dozens of other things. Get the parsing subtly wrong and the rendered
frame drifts away from what a real terminal would have shown.

`VtScreen` — the public type of the standalone `VcrSharp.Terminal` library — is built around the
canonical **Paul Williams VT500 parser state machine**. That state machine (Ground, Escape, CSI, OSC,
DCS, and the rest) is the well-trodden, correct way to dispatch a terminal byte stream: it tells you,
for every byte, which state you are in and what to do next. Building on it rather than on ad-hoc string
matching is what lets the engine handle the full breadth of real-world output: complete SGR styling
(bold, dim, italic, the underline variants including styled and colored underlines, reverse, conceal,
strike, overline, blink, and 16/256/truecolor), DEC private modes, the alternate screen, scroll regions,
line editing, tab stops, cursor save and restore, content-preserving resize, UTF-8 with correct
grapheme and emoji widths (ZWJ sequences, skin-tone modifiers, variation selectors, combining marks),
and DEC line-drawing.

Correctness here is not academic. A recording is only useful if it looks like what the user would have
seen, and every one of those features shows up in ordinary terminal output. A prompt theme uses
truecolor SGR; a TUI uses the alternate screen and scroll regions; an emoji in a commit message needs the
right width or everything after it shifts. The engine has to get all of it right for the frame to be
faithful.

Here is the engine's SGR attribute model rendered straight to SVG — reverse, dim, strikethrough,
overline, underline, and conceal, plus the bold/italic combinations — every attribute parsed from the
shell's byte stream and drawn from the cell grid, with no browser anywhere in the path:

<VcrTape src="../demos/sgr-styles.svg" />

### Glyphs the font never had to supply

Styling is only half of fidelity; the other half is shape. Box-drawing, block-element, and powerline
glyphs are how prompts and TUIs draw their frames, separators, and bars — and a viewer can't be relied on
to have a font with those code points. So the SVG renderer doesn't depend on one. When `VtScreen` reports
a cell holding one of those glyphs, the renderer **draws it as a vector path** rather than as a typeset
character. The line segments, corners, shaded blocks, and powerline arrows are computed from the cell's
geometry, so they tile seamlessly into solid borders and bars regardless of which font the viewer happens
to have. (Ordinary text characters still ride on the named font family; only these structural glyphs are
synthesized as paths.)

That is what keeps the structure of SVG output font-independent. The separators and branch symbol of a
powerline prompt render identically whether or not the machine viewing the SVG has a patched Nerd Font installed:

<VcrTape src="../demos/powerline.svg" />

## Conformance, and a deliberately narrow scope

Claiming a terminal engine is correct is easy; proving it is the work. `VtScreen` is conformance-tested
against a **vendored copy of the libvterm corpus** — the test suite from neovim's terminal library, used
under its MIT license — a set of `.test` files of assertions about what the grid should contain after a
given byte stream.

The test run regenerates a scoreboard rather than freezing a number into prose: see
`docs/vt-conformance-scoreboard.md` in the repository for the current count of corpus files and the
share of grid-observable assertions that pass. Those figures drift as assertions are enabled, so the live
scoreboard — not this page — is the source of truth. What does not drift is the **zero-crashes**
guarantee: it's enforced as a hard fuzz gate, so no matter how pathological the input, the engine must
not fall over, because real shells and broken programs emit genuinely strange byte sequences. The largest
remaining gap is **true reflow on resize** (re-wrapping existing content when the column count changes),
which is deliberately deferred.

That deferral reflects a scope philosophy worth stating plainly: **VCR# is trying to match the behavior
needed for playback rendering, not to be a daily-driver terminal emulator.** A terminal you live in all
day has to handle decades of edge cases that almost never appear in a short, scripted demo. VCR# instead
targets the documented and source-confirmed behavior that actually shows up when you record a tape, and
draws the line where chasing the long tail would cost far more than it returns. The scoreboard isn't a
number to be embarrassed by — it's a measured statement of exactly which terminal behaviors VCR# renders
faithfully today.

## Never missing a frame

There is a subtlety in how the grid becomes frames. Capture is **event-driven**: a drain thread snapshots
the grid after every chunk of bytes the shell writes and keeps each snapshot that differs from the last,
rather than sampling on a timer that could land between two transient TUI states. Input is paced to match,
so an interactive app has time to redraw between key presses.
[How capture decides a recording is finished](xref:docs.explanation.capture-finishes) covers that model in
full — the capture loop, input pacing, how the end of a recording is detected, and how the captured frames
are resampled for each output format.

## What "browserless" buys you

Dropping the browser is not just an internal cleanup — it changes what the tool requires from you.

- **No terminal server, no browser to install.** The two heaviest dependencies are simply gone. You
  install the .NET tool and that's it for the engine.
- **SVG output needs nothing external at all.** Because the SVG renderer emits text and draws box, block,
  and powerline glyphs as vector paths, it needs no font on the machine that renders it, let alone FFmpeg;
  the text is drawn by the viewer in its own monospace font. This is
  why the documentation reaches for SVG in first-run and no-setup examples.
- **FFmpeg is the only external binary, and only sometimes.** It's required exclusively for the animated
  raster formats — `.gif`, `.mp4`, and `.webm`. SVG, PNG, and frame-directory output are produced entirely
  in-process. See the [FFmpeg options reference](xref:docs.reference.ffmpeg-options) for which formats need
  it.

> [!NOTE]
> If you have older tapes or docs that mention starting a browser, a terminal server, or a "startup
> script," they predate the rewrite. None of those mechanisms exist anymore — the shell, the engine, and
> the renderers all run inside `vcr`.

## One thin platform seam

A nice consequence of doing everything in-process is that almost none of it is platform-specific.
Everything above the pseudo-terminal — the VT500 engine, the cell grid, both renderers, the command loop,
and frame capture — is identical byte-for-byte across Windows, Linux, and macOS. The only thing that
differs per operating system is how the pseudo-terminal is created and how the raw console is wired up:

- **Windows** uses **ConPTY** (the pseudo-console available since Windows 10 1809) and defaults to pwsh.
- **Linux and macOS** use `posix_openpt` plus `posix_spawn` and default to bash. (A managed `fork`/`exec`
  would be unsafe in a multithreaded CLR, so VCR# spawns the child the safe way.)

That single seam — call it the PTY launch — is the entire surface area of platform difference. Keeping it
small is deliberate: it means a tape renders the same everywhere, and a bug in the engine is a bug
everywhere rather than a Windows-only or Unix-only mystery.

## See also

- [How capture decides a recording is finished](xref:docs.explanation.capture-finishes) — the companion
  explanation of how the event-driven capture decides output has settled and the recording is done.
- [Output formats](xref:docs.reference.output-formats) — which formats are produced in-process (SVG, PNG,
  frames) and which reach for FFmpeg (GIF, MP4, WebM), with the transparency matrix.
- [How interactive recording works](xref:docs.explanation.interactive-recording) — the same engine run in
  reverse, capturing your keystrokes to author a tape instead of playing one back.
- [Configuration options](xref:docs.reference.configuration-options) — every `Set` setting, including the
  timing values (`InactivityTimeout`, `MaxWaitForInactivity`) the capture uses to detect the end of a recording.

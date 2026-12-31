---
title: "Welcome"
description: "A browserless .NET terminal recorder that turns .tape files into SVGs, GIFs, and videos"
uid: "docs.index"
order: 0
---

A .NET terminal recorder that turns `.tape` files into SVGs, GIFs, and videos. Write your terminal demos as code, then render them to a recording.

<VcrTape src="vcr-install.svg" />

VCR# is **browserless** — it runs your shell over an in-process pseudo-terminal and renders frames with a from-scratch VT500 engine, so there is no ttyd, Chromium, or other runtime to install. SVG and PNG output need no external tools; only GIF, MP4, and WebM require [FFmpeg](xref:docs.reference.ffmpeg-options) on your PATH.

## Installation

Install VCR# as a global .NET tool:

```bash
dotnet tool install --global vcr
```

> [!NOTE]
> VCR# was rewritten substantially after `0.0.35`. If you depend on the pre-rewrite behavior and aren't ready to migrate, pin that version with `dotnet tool install --global vcr --version 0.0.35`.

## What you can do

- **Record tapes** — script a demo in a `.tape` file and render it to SVG, GIF, MP4, WebM, PNG, or a frame directory.
- **Snap or capture a one-off** — point `vcr snap` / `vcr capture` at any command for a quick static or animated SVG, no tape required.
- **Record interactively** — drive a real shell and let `vcr record` author the `.tape` for you from your keystrokes.
- **Share settings via presets** — hoist common configuration into a `vcr.toml` and pull it into tapes with `Use`.

## Where to go next

The documentation is organized into four areas — start where it fits your goal.

### Tutorials — learn by doing

- [Getting started](xref:docs.tutorials.getting-started) — create your first recording in five minutes.
- [Build a typing demo](xref:docs.tutorials.typing-demo) — script keystrokes and pace the typing.
- [Capture real command output with Exec](xref:docs.tutorials.exec-commands) — record what a real command prints.
- [Build a doc widget](xref:docs.tutorials.build-a-doc-widget) — capture a real command's output as an embeddable SVG.
- [Record and replay a session](xref:docs.tutorials.record-and-replay) — author a tape by typing in a live shell.

### How-to guides — solve a specific task

- [Render static widgets](xref:docs.how-to.static-widgets) — emit a single settled frame with `Mode static`.
- [Choose a theme](xref:docs.how-to.themes) — apply one of the built-in color schemes.
- [Output multiple formats](xref:docs.how-to.multiple-formats) — render one tape to several targets at once.
- [Get transparent backgrounds](xref:docs.how-to.transparency) — produce real alpha with SVG, PNG, and WebM.

### Explanation — understand how it works

- [The browserless engine](xref:docs.explanation.browserless-engine) — why there is no browser, and what runs instead.
- [How capture finishes](xref:docs.explanation.capture-finishes) — how VCR# decides a recording is done.

### Reference — look up the details

- [Tape syntax](xref:docs.reference.tape-syntax) — every command you can put in a `.tape` file.
- [Configuration options](xref:docs.reference.configuration-options) — every `Set` setting and its default.
- [CLI commands](xref:docs.reference.cli-commands) — the full set of `vcr` verbs and options.

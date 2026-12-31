---
title: "Capture Screenshots"
description: "Grab a specific frame mid-recording as a standalone PNG or SVG image."
uid: "docs.how-to.screenshots"
order: 2100
---

## Overview

Use `Screenshot` to capture a single frame mid-recording as a standalone image while a
tape plays. The command grabs whatever the terminal grid holds at that point and writes
it to disk; the rest of your recording continues normally to its own `Output` target.

> [!TIP]
> If you want one still image of a command's *final* state — not a frame plucked from the
> middle of a run — reach for static-mode SVG widgets instead. See
> [Build static SVG widgets](xref:docs.how-to.static-widgets).

## Basic screenshot capture

```tape
Screenshot "filename.svg"
```

The format is auto-detected from the file extension:

- **`.svg`** — vector, lightweight, text-selectable, scales crisply. Drawn directly by
  VCR#'s SVG renderer, so it needs no FFmpeg and no installed font. Prefer it for anything
  you embed in docs or a README.
- **`.png`** — raster, pixel-perfect. Rendered in-process with an installed monospace
  font (no FFmpeg).

Those are the only two formats. Any other extension (`.jpg`, `.gif`, none) stops the
recording with "Recording can screenshot to .svg or .png". A path that starts with a digit
or `.`, or contains a space, must be quoted (`Screenshot "01-status.svg"`), so the examples
here quote every path.

### Example

```tape
Output "demo.svg"

Type "docker ps"
Enter
Wait
Screenshot "containers.svg"    # capture the current state
```

## Timing your screenshots

A `Screenshot` captures the grid at the exact moment it runs, so place it after the output
you want has appeared.

**Capture when specific output appears** with `Wait`:

```tape
Type "npm test"
Enter
Wait /tests passed/             # block until this matches
Screenshot "test-results.svg"
```

**Capture when the command has finished** with a bare `Wait` (no pattern). In a typed
session this blocks until the shell prompt comes back — handy when you don't have a
reliable string to match. It is not an inactivity wait: it fails the recording if the
prompt has not returned within `WaitTimeout` (15s by default).

```tape
Type "dotnet --list-sdks"
Enter
Wait                            # block until the shell prompt returns
Screenshot "sdks.svg"
```

This is a real SVG screenshot captured mid-recording with
`Screenshot "screenshot-svg.svg"`. The text is selectable and the image stays crisp at any
size:

<VcrTape src="../demos/screenshot-svg.svg" />

## Catch settled output after an `Exec` command

`Exec` launches your command as the shell's hidden foreground process when the recording
starts — it is not a step that finishes before the next line runs. A `Screenshot` on the
line after `Exec` therefore fires immediately, usually before the command has drawn
anything. Give the screenshot something to wait for, and give it a different file name
from the tape's `Output` (the `Output` is written last and would overwrite it).

**Option 1 — `Wait`, then `Screenshot`.** In an `Exec` tape a bare `Wait` returns when the
command's process exits (within `WaitTimeout`, 15s by default). For an app that stays
running, wait for text it draws instead (`Wait /Total/`); that form fails the recording if
the process exits without ever drawing the text:

```tape
Output "table-recording.svg"
Exec "my-tui --render-table"
Wait                            # block until the command exits
Screenshot "table.svg"
```

**Option 2 — make `Screenshot` settle automatically** with
`Set ScreenshotWaitForInactivity true`. Every `Screenshot` then waits for the grid to stop
changing before it captures:

```tape
Output "table-recording.svg"
Set ScreenshotWaitForInactivity true     # wait for the grid to stop changing
Exec "my-tui --render-table"
Screenshot "table.svg"
```

By default the grid must be unchanged for 500ms; tune that window with
`Set ScreenshotInactivityTimeout`:

```tape
Set ScreenshotWaitForInactivity true
Set ScreenshotInactivityTimeout 1s       # require 1s of inactivity
```

> [!NOTE]
> The quiet window starts counting as soon as the `Screenshot` runs, so a command that takes
> longer than the window to print its *first* output (`dotnet run`, for example) is captured
> as a blank screen. Raise `ScreenshotInactivityTimeout` past the startup time, or use
> Option 1 with a pattern.

## Multiple screenshots in one recording

Capture different stages of a workflow without recording it more than once:

```tape
Output "tutorial.svg"

Type "git status"
Enter
Wait
Screenshot "01-status.svg"

Type "git add ."
Enter
Wait
Screenshot "02-add.svg"

Type "git commit -m 'snapshot'"
Enter
Wait
Screenshot "03-commit.svg"
```

## Keep setup out of the shot with `Hide` / `Show`

Wrap setup in `Hide` / `Show` to keep it out of the recording while still capturing a clean
screenshot. Commands keep running while hidden — only frame capture pauses:

```tape
Output "demo.svg"

Hide
Type "cd project"               # setup runs but isn't recorded
Enter
Wait
Type "clear"
Enter
Wait
Show

Type "npm test"
Enter
Wait
Screenshot "results.svg"        # captured; the setup wasn't recorded
```

See [Hide setup commands](xref:docs.how-to.hide-setup) for more on `Hide` / `Show`.

## Troubleshooting

**Screenshot is blank, partial, or mid-animation.**
The `Screenshot` ran before the output was complete. Put a `Wait /pattern/` for text that
marks the finished state before it, or set `Set ScreenshotWaitForInactivity true` to wait
for the grid to stop changing. Both are shown in the `Exec` section above.

**The screenshot is an animation, not a still.**
It has the same path as the tape's `Output`, which is written last and overwrote it. Use
different file names.

**Screenshot file is not created.**
The recording stops with an error if the extension is not `.svg` or `.png`. A missing
parent directory is not the cause — VCR# creates it. A relative path is resolved against
the directory you run `vcr` from, not the tape's directory.

## See also

- [Build static SVG widgets](xref:docs.how-to.static-widgets) — `Set Mode static` with
  `Set Size fit` for one settled frame cropped to its content.
- [Hide setup commands](xref:docs.how-to.hide-setup) — keep `cd`, `clear`, and other setup
  out of the recorded frames.

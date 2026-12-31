---
title: "How Capture Decides a Recording Is Finished"
description: "The event-driven never-miss-a-frame capture model, how the end-of-tape settle decides a recording is done, and how the captured frames are resampled for SVG and raster output"
uid: "docs.explanation.capture-finishes"
order: 3300
---

A recorder has to decide two things: which frames the program produced, and when it has finished. A
timer-based recorder guesses at both. VCR# captures every distinct grid the shell emits and watches for
the screen to go quiet. This page explains why capture is event-driven, how the settle logic works, and
how the captured frames become each output format.

## Capture is event-driven

A common way to record a terminal is to take a screenshot on a fixed timer, say fifty times a second, and
stitch the screenshots into video. VCR# does not sample on a timer.

A background drain thread reads the pseudo-terminal's output and snapshots the cell grid **after every
chunk of bytes the shell writes**. Each snapshot is reduced to a content fingerprint; if the fingerprint
matches the previous frame, the snapshot is discarded as redundant. Every grid that differs from the one
before it becomes a captured frame. Capture is driven by output, with no clock involved.

The difference matters most for TUI applications, which produce **transient states**: a spinner that
advances one glyph, a progress bar that ticks, a menu that flashes open and closed between two
keystrokes. A fixed-rate sampler can land *between* two of those states and miss the one in the middle,
so the recording differs from the real run. Snapshotting on every output chunk captures every distinct
grid the program drew, and the fingerprint discards only identical ones. (The one hard limit is a safety
cap of 6,000 captured frames per recording; past it, intermediate frames are dropped but the final frame
is still kept.)

This demo records a table that redraws in place every 24 ms or so. Each redraw was a real, distinct grid,
so each one was captured as its own frame:

<VcrTape src="../demos/never-miss-frame.svg" />

## Input is paced so the program can keep up

Event-driven capture only helps if the program has time to redraw between the inputs you send it, so
VCR# also **paces input**.

Writing to a pseudo-terminal is instant, so a burst of key presses with no gap between them would reach
a TUI faster than it can repaint, and several presses would collapse into one captured frame. To prevent
that, every special key and modifier chord a tape sends is followed by a fixed pause of roughly 24 ms.
That gap gives an interactive app time to process the key and repaint before the next one arrives, which
keeps the captured frames lined up with the inputs that caused them.

Typed text and repeated keys are slower still, because they are paced by `TypingSpeed` (60 ms by
default): `Type` waits that long after each character, and a key with a repeat count waits that long
*plus* the 24 ms pace between presses. `Type@speed` and the per-key `@speed` override the delay for one
command, which helps when an app needs more time to settle between presses. See
[keyboard input](xref:docs.how-to.keyboard-input) for the syntax and
[timing knobs](xref:docs.how-to.timing) for when to use it.

## How VCR# decides the recording is finished

When a recording stops depends on two things: what the tape itself waits for, and what VCR# does after
the last tape command.

### During the tape: `Sleep` and `Wait`

While the tape is running, nothing waits unless the tape says so. `Sleep` pauses for a fixed time.
`Wait /pattern/` polls the terminal's text until the regular expression matches. A bare `Wait` with no
pattern does the same thing with a built-in pattern for the shell prompt, so in a tape that types into
an interactive shell it means "wait until the prompt is back." It is a pattern match, not an inactivity
timer.

Where a `Wait` looks is its *scope*. The default, `Wait+Buffer`, searches the visible grid plus any rows
that have scrolled off the top since the previous `Wait`, so output that arrives fast enough to leave the
screen before the next poll is still found. (That history is a bounded scrollback of 1,000 rows.)
`Wait+Screen` searches only the visible grid, and `Wait+Line` only the row the cursor is on. Text that
is still visible from before the previous `Wait` can match again in the `Buffer` and `Screen` scopes.

Every `Wait` has a deadline: `WaitTimeout`, 15 seconds by default, overridable per command with
`Wait@timeout`. A `Wait` that reaches it fails the recording with a timeout error instead of hanging.

`Exec` changes one thing here. A tape with an `Exec` does not run an interactive shell: all of the tape's
`Exec` lines are joined into one command line that is launched, hidden, when the recording starts, and
the shell exits when that command line finishes. `Exec` is therefore not a step the tape waits on. And
because a shell that has exited will never print another prompt, a bare `Wait` in an `Exec` tape is
satisfied by the process exiting: it means "wait until the command has exited." A `Wait /pattern/` is
stricter. If the process exits and the pattern never appeared, the wait fails the recording at once,
since the text it was waiting for can no longer arrive.

### After the tape: one settle

Once the last tape command has run, the recording is not immediately closed. VCR# watches the screen and
waits for it to stop changing. This is the **settle**, and it happens once, at the end of every tape,
whether or not the tape uses `Exec`. Two settings govern it:

- **`InactivityTimeout`** (default 5s): how long the screen must stay unchanged before VCR# concludes
  the output has settled. Each change to the screen resets this clock.
- **`MaxWaitForInactivity`** (default 120s): an absolute ceiling. A program that keeps redrawing
  forever (a log tail, a spinner that never stops) would never satisfy the inactivity check, so the
  settle stops at this cap.

The settle ends when *either* the screen has been still for `InactivityTimeout`, *or* the settle has
lasted `MaxWaitForInactivity`. In a tape with `Exec` there is also a two-second minimum, so a
slow-starting command isn't declared settled before it has printed anything.

After the settle, VCR# appends one last frame of the settled grid if it differs from the last frame
captured. The final frame of every recording is therefore the program's *finished* output, not a frame
caught halfway through a repaint.

The settle decides when the output has finished, and so how long `vcr` takes to run. The idle time it
spends confirming that nothing more is coming is not part of the recording. The recording's length is
set by **`EndBuffer`** (default 1s; `HoldDuration` is an alias): it ends `EndBuffer` after its last
moment of interest, which is the last change to the screen or the end of the tape's commands, whichever
is later. The final frame is held for one second by default. Raise `EndBuffer` for a longer hold; a
trailing `Sleep` also extends the ending, because it moves the end of the tape's commands later.

> [!NOTE]
> In these `Set` durations a bare number is seconds, so `Set EndBuffer 3` and `Set EndBuffer 3s` mean the
> same thing. The
> [duration parsing reference](xref:docs.reference.duration-parsing) covers the units.

With the settle and `EndBuffer`, most tapes need no trailing `Sleep`. The exception is a program that
goes silent for longer than `InactivityTimeout` in the middle of its work: the settle cannot tell that
pause from the end. For that case, add an explicit [`Wait`](xref:docs.how-to.waiting) on text you know
the program prints last.

## Two consumers of the same frames

The capture stage produces one thing: a de-duplicated sequence of distinct grids, each with the
real-world time it occurred. What happens to that sequence differs between the animated SVG and the
raster formats.

**The animated SVG is down-sampled to `Framerate`.** An animated SVG that carried every micro-update of a
fast TUI would be enormous, so the SVG writer quantizes the captured timeline into fixed windows at
`Framerate` (default 50) frames per second. Within each window it keeps **the last grid state**, so each
frame shows the state the program had reached by the end of that slice. Only updates shorter than one
frame are dropped.

**The raster formats render every captured frame, then let FFmpeg resample.** For GIF, MP4, and WebM each
captured grid is rasterized and handed to FFmpeg with its real duration (with a floor of 40 ms per frame),
and FFmpeg's `fps` filter then resamples the result to `Framerate`. A frame directory gets every captured
frame as a PNG plus the timing manifest, with no resampling. A `.png` output is different again: it is a
single still of the final frame.

`Framerate` therefore controls resampling for every animated format: it sets how finely the captured
frames are quantized into the output's timeline. Raise it for a smoother, larger file of a busy TUI;
lower it for a smaller file when fine motion doesn't matter.

> [!TIP]
> If an animated SVG looks like it skipped a transient state you know happened, raise `Framerate` so each
> quantization window is short enough to land on it. If the file is larger than you want and the motion is
> coarse, lower it. The capture has the frame; the resampling window was too wide to show it.

## See also

- [Tune capture timing](xref:docs.how-to.timing)
- [How VCR# renders a terminal without a browser](xref:docs.explanation.browserless-engine)
- [Wait for output before continuing](xref:docs.how-to.waiting)
- [Configuration options reference](xref:docs.reference.configuration-options)

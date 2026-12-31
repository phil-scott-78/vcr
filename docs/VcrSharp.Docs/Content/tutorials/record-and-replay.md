---
title: "Record a Session and Replay It"
description: "Drive a real shell to author a tape from your keystrokes, then play it back to an SVG."
uid: "docs.tutorials.record-and-replay"
order: 1400
---

In this tutorial you will do a complete round trip: record a live shell session with `vcr record`, let
VCR# write the `.tape` file from what you typed, then play that tape back with `vcr` to produce an SVG.
Instead of hand-writing `Type` and `Enter` commands, you perform the demo once and replay it as many
times as you like.

It takes about ten minutes. By the end you will have a tape you authored by typing, and a rendered
recording of the session.

> [!NOTE]
> Recording and replaying needs **no browser and no extra tools**. VCR# runs the shell in-process and
> renders SVG directly. FFmpeg is only needed if you later choose a GIF or video target.

The session you record is an ordinary interactive shell: a command typed at a prompt, then its output.
This is a tape of that kind played back:

<VcrTape src="../demos/hello-world.svg" />

## Step 1: Record a session

Run `record` with the path you want the tape written to:

```powershell
vcr record session.tape
```

VCR# launches a real shell over an in-process pseudo-terminal and puts your console into raw
pass-through mode, so **the shell takes over your current terminal**. You see the live session and type
into it directly, and your commands run for real.

Type a short demo. For example:

```text
echo Hello from a recorded session
```

Press Enter, let it run, then end the session by typing `exit` (or pressing `Ctrl+D`). VCR# restores
your console and writes `session.tape`.

If you omit the path, the tape is written to `recording.tape`.

> [!IMPORTANT]
> `record` captures your **keystrokes** (the input byte-stream), not the shell's output. It never has
> to parse what the shell printed, so it works identically in PowerShell, cmd, bash, zsh, and fish. For
> details, see <xref:docs.explanation.interactive-recording>.

## Step 2: Look at the tape

Open `session.tape`. VCR# transcribed your keystrokes into tape commands:

```tape
Type "echo Hello from a recorded session"
Enter
```

The converter did three things:

- Consecutive printable characters were merged into a single `Type "..."`.
- The trailing `exit` (or `Ctrl+D`) you used to end the session was stripped, along with the pause
  before it.
- If you paused for about a third of a second or more *between* keystrokes (before pressing Enter,
  say), your tape also has a `Sleep` line at that point, with the duration you waited (capped at ten
  seconds).

There is **no `Output` line yet**, because `record` only writes input commands. You add the output
target in the next step. You can also edit the tape now: adjust or remove `Sleep` lines, or delete a
stray keystroke. See <xref:docs.reference.tape-syntax> for the full grammar.

## Step 3: Replay it to an SVG

Add an `Output` line to the top of the tape. SVG needs no extra tooling, so it is the easiest target to
start with:

```tape
Output session.svg

Type "echo Hello from a recorded session"
Enter
```

Then replay the tape:

```powershell
vcr session.tape
```

VCR# launches a fresh shell, replays your typing character by character, records the output, waits for
the screen to go quiet, and writes `session.svg`. Open it in any browser or image viewer to see the session play back.

> [!TIP]
> For a GIF, change the line to `Output session.gif` and run `vcr session.tape` again. GIF,
> MP4, and WebM are encoded with FFmpeg, so it must be on your `PATH` for those formats. See
> <xref:docs.reference.output-formats>.

## A note on the recording flags

`record` accepts `--theme`, `--cols`, `--rows`, and `--font-size`:

```powershell
vcr record session.tape --theme "Dracula" --cols 80 --rows 24 --font-size 18
```

These flags set the **generated tape's `Set` header**, the configuration used during *playback*. They
do not change the appearance of the live session, which uses your own terminal as-is. The command above
writes `Set Theme "Dracula"`, `Set Cols 80`, and so on into `session.tape`, and those lines take effect
when you replay it in Step 3.

Likewise, `--shell` records (and, on playback, launches) a specific shell. When it differs from your
platform default, a `Set Shell "..."` line is added so playback uses the same shell:

```powershell
vcr record session.tape --shell bash
```

## What you have

You authored a tape by typing a real session, then replayed it to an SVG. The tape is a text file, so
you can re-render it to any output format, change its theme, or edit it by hand.

## See also

- <xref:docs.how-to.record-interactively>: the `record` command in depth, with options, captured keys,
  and troubleshooting.
- <xref:docs.explanation.interactive-recording>: why capturing input (not output) makes recording
  shell-agnostic.
- <xref:docs.tutorials.getting-started>: write a tape by hand from scratch.
- <xref:docs.reference.cli-commands>: every `vcr` command and option.

---
title: "Tune Capture Timing for Slow or Long Commands"
description: "Fix recordings that end too early, cut off a long command, or hold the final frame too long or too briefly, using the settle settings"
uid: "docs.how-to.timing"
order: 2900
---

## Overview

VCR# decides when a recording is finished by watching the screen. If that decision comes too early, a
slow or long command gets cut off; the same wait also determines how long the final frame stays on
screen. This guide explains the one wait involved and maps each symptom to the setting that fixes it.

## How a recording ends

Every tape, with or without `Exec`, ends the same way:

1. The command loop runs your `Type`, key, `Sleep`, and `Wait` commands in order.
2. VCR# then **settles**: it waits until the screen has not changed for `InactivityTimeout`. It gives up
   waiting once `MaxWaitForInactivity` has passed, even if the screen is still changing.
3. The settled screen is recorded as the final frame and the outputs are encoded.

A tape that uses `Exec` adds one rule: the settle lasts **at least 2 seconds**, so a command that is
still starting up is not mistaken for a finished one.

This is the only settle. There is no separate wait before the command loop and none after each
individual command. In an `Exec` tape with no `Wait` commands the loop finishes immediately, so the
settle is the only thing that waits for the command to run.

| Setting | Default | What it controls |
|---|---|---|
| `InactivityTimeout` | `5s` | How long the screen must stay unchanged before the recording is considered finished. |
| `MaxWaitForInactivity` | `120s` | The longest the settle will wait in total. |

Both are `Set` durations, so **always write a unit**: `s` or `ms`. A bare integer in a `Set` duration
is parsed as **days** — `Set InactivityTimeout 2` is two days, not two seconds — and the minutes suffix
is a parse error in a `Set` line (`Set MaxWaitForInactivity 10m` fails; write `600s`). Tape commands are
more forgiving: a bare number in `Sleep` or `Wait@` means seconds, and `Wait@10m` works. See
[Duration parsing](xref:docs.reference.duration-parsing) for the full trap list.

## Symptom: the recording ends before the command prints anything

The settle starts counting as soon as the command loop ends. If a command stays silent for longer than
`InactivityTimeout` before its first line of output — a tool that spends several seconds connecting or
compiling — the screen never changes, and VCR# finishes on an empty frame.

Widen the quiet window so the silence is not mistaken for completion:

```tape
Set InactivityTimeout 20s       # the tool is silent for a while before its first line
Exec "slow-connecting-cli"
```

## Symptom: a bursty command gets cut off between phases

The same thing happens mid-run. A command that prints in bursts, pausing longer than
`InactivityTimeout` between phases, is declared finished during one of those pauses:

```tape
Set InactivityTimeout 15s       # this tool goes quiet for ~10s between phases
Exec "long-staged-build"
```

## Symptom: a long command is cut off while still printing

`MaxWaitForInactivity` (default `120s`) is the hard cap on the settle. A command that is still producing
output two minutes after the command loop ended is cut off at the cap. Raise it for long jobs:

```tape
Set MaxWaitForInactivity 600s   # a full build can run several minutes
Exec "dotnet build -c Release"
```

For a long, bursty command you usually raise **both** settings: the recording ends when the screen has
been quiet for `InactivityTimeout`, *or* when the settle reaches `MaxWaitForInactivity`, whichever comes
first.

> [!NOTE]
> `MaxWaitForInactivity` is also the cap used by `Screenshot` when
> [`ScreenshotWaitForInactivity`](xref:docs.how-to.screenshots) is on.

## Wait for a specific line instead

When you can name the line that signals completion, an explicit [`Wait`](xref:docs.how-to.waiting) is more
precise than tuning the quiet window. It blocks inside the command loop until the pattern is on screen, so
the settle does not start until the command has really reached that point:

```tape
Exec "dotnet build -c Release"
Wait@10m /Build succeeded/      # block on the real completion line
```

The `@10m` is that `Wait`'s own timeout; it is independent of `MaxWaitForInactivity`. A `Wait` in an
`Exec` tape also returns as soon as the process exits, whether or not the pattern appeared.

## Symptom: the final frame holds too long, or not long enough

The hold on the final frame is not a separate setting — it falls out of the settle. The recording's clock
keeps running while VCR# waits for the screen to go quiet, so the last frame stays up for about as long as
that wait took: roughly `InactivityTimeout` after the last change on screen (5 seconds by default).

To shorten the hold, shorten the quiet window. Do this only when the command has no pauses longer than the
new value, or it will be cut off:

```tape
Set InactivityTimeout 1500ms    # ends about 1.5s after the last output
Exec "show-final-report"
```

To lengthen it, raise `InactivityTimeout`, or end the tape with a `Sleep`, which adds to the hold:

```tape
Type "echo done"
Enter
Wait
Sleep 3s                        # 3s here plus the settle after it
```

In an animated SVG or GIF that loops, this hold is the pause before the loop restarts. With
[`Set Loop false`](xref:docs.reference.configuration-options) the final frame stays up indefinitely, so
the hold length matters less. A `.png` output and a `Mode static` `.svg` are single frames, so there is
nothing to hold — but the settle still has to finish before they are written.

> [!TIP]
> The settle also sets the minimum time a render takes: every recording spends at least
> `InactivityTimeout` waiting after its last output. If a batch of quick, deterministic tapes feels slow
> to render, a shorter `InactivityTimeout` is the lever.

## Settings that currently have no effect

These timing settings are accepted in a tape or `vcr.toml` preset, but nothing reads them, so setting them
changes nothing in the output:

- `StartupDelay`
- `StartWaitTimeout`
- `StartBuffer`
- `EndBuffer` (and its alias `HoldDuration`)

Use `InactivityTimeout`, a `Wait`, or a trailing `Sleep` as described above instead.

## See also

- [Wait for output patterns](xref:docs.how-to.waiting) — block on a specific line instead of on general quiet
- [Pause with Sleep](xref:docs.how-to.sleeping) — fixed pauses inside the tape
- [Configuration options](xref:docs.reference.configuration-options) — every setting and its default
- [How capture finishes](xref:docs.explanation.capture-finishes) — why the settle exists and how it ends a recording
- [Duration parsing](xref:docs.reference.duration-parsing) — the seconds-vs-days bare-number traps

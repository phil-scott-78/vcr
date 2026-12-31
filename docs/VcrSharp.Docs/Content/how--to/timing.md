---
title: "Tune Capture Timing for Slow or Long Commands"
description: "Fix recordings that end too early or cut off a long command, and set how long the final frame holds"
uid: "docs.how-to.timing"
order: 2900
---

## Overview

Two separate things happen at the end of a recording. First VCR# has to decide that the output has
finished; if that decision comes too early, a slow or long command gets cut off. Then it holds the final
frame for a moment before the recording ends. This guide maps each symptom to the setting that fixes it.

## How a recording ends

Every tape, with or without `Exec`, ends the same way:

1. The command loop runs your `Type`, key, `Sleep`, and `Wait` commands in order.
2. VCR# then **settles**: it waits until the screen has not changed for `InactivityTimeout`. It gives up
   waiting once `MaxWaitForInactivity` has passed, even if the screen is still changing.
3. The recording ends `EndBuffer` after its last moment of interest — the last screen change, or the end
   of the tape's commands, whichever is later.

A tape that uses `Exec` adds one rule: the settle lasts **at least 2 seconds**, so a command that is
still starting up is not mistaken for a finished one.

The settle only exists to detect that output has finished. The idle time it spends waiting is **not**
part of the recording; it only affects how long `vcr` takes to run. There is no separate wait before the
command loop and none after each individual command, so in an `Exec` tape with no `Wait` commands the
settle is the only thing that waits for the command to run.

| Setting | Default | What it controls |
|---|---|---|
| `InactivityTimeout` | `5s` | How long the screen must stay unchanged before the output is considered finished. |
| `MaxWaitForInactivity` | `120s` | The longest the settle will wait in total. |
| `EndBuffer` (alias `HoldDuration`) | `1s` | How long the final frame is held before the recording ends. |

All three take a duration with a unit (`ms`, `s`, or `m`); a bare number means seconds, so
`Set EndBuffer 2` is the same as `2s`. See [Duration parsing](xref:docs.reference.duration-parsing) for
the full rules.

## Symptom: the recording ends before the command prints anything

The settle starts counting as soon as the command loop ends. If a command stays silent for longer than
`InactivityTimeout` before its first line of output — a tool that spends several seconds connecting or
compiling — the screen never changes, and VCR# finishes on an empty screen.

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

A larger `InactivityTimeout` never makes the recording itself longer. Its only cost is that `vcr` waits
that much longer after the last output before it starts encoding.

## Symptom: a long command is cut off while still printing

`MaxWaitForInactivity` (default `120s`) is the hard cap on the settle. A command that is still producing
output two minutes after the command loop ended is cut off at the cap. Raise it for long jobs:

```tape
Set MaxWaitForInactivity 10m    # a full build can run several minutes
Exec "dotnet build -c Release"
```

For a long, bursty command you usually raise **both** settings: the output is considered finished when
the screen has been quiet for `InactivityTimeout`, *or* when the settle reaches `MaxWaitForInactivity`,
whichever comes first.

> [!NOTE]
> `MaxWaitForInactivity` is also the cap used by `Screenshot` when
> [`ScreenshotWaitForInactivity`](xref:docs.how-to.screenshots) is on.

## Wait for a specific line instead

When you can name the line that signals completion, an explicit [`Wait`](xref:docs.how-to.waiting) is more
precise than tuning the quiet window. It blocks inside the command loop until the pattern appears, so the
settle does not start until the command has really reached that point:

```tape
Exec "dotnet build -c Release"
Wait@10m /Build succeeded/      # block on the real completion line
```

The `@10m` is that `Wait`'s own timeout; it is independent of `MaxWaitForInactivity`. If the `Exec`
process exits without the pattern ever appearing, the `Wait` fails and the recording stops with an error,
so a failed build is not recorded as if it had succeeded.

## Symptom: the final frame flashes by, or lingers too long

Set the hold with `EndBuffer` (its alias `HoldDuration` sets the same value). The default is one second:

```tape
Set EndBuffer 3s                # hold the finished output for three seconds
Exec "show-final-report"
```

The hold is measured from the last screen change or from the end of the tape's commands, whichever is
later. A trailing `Sleep` therefore still counts, and `EndBuffer` is added on top of it:

```tape
Set EndBuffer 500ms

Type "echo done"
Enter
Wait
Sleep 2s                        # the result stays up for 2s, then the 500ms EndBuffer
```

In an animated SVG or GIF that loops, this hold is the pause before the loop restarts. With
[`Set Loop false`](xref:docs.reference.configuration-options) the final frame stays up indefinitely once
the animation has played. A `.png` output and a `Mode static` `.svg` are single frames, so `EndBuffer`
does not apply to them.

> [!TIP]
> Every render spends at least `InactivityTimeout` waiting after the last output, even though that wait
> is not recorded. If a batch of quick, deterministic tapes feels slow to render, a shorter
> `InactivityTimeout` is the lever — as long as no command pauses for longer than the new value.

## Deprecated timing settings

Three older timing settings still parse so that existing tapes keep working, but they have no effect and
print a deprecation warning when a tape uses them:

| Setting | Warning |
|---|---|
| `StartupDelay` | `'Set StartupDelay' is deprecated — it has no effect; the shell starts immediately.` |
| `StartWaitTimeout` | `'Set StartWaitTimeout' is deprecated — it has no effect; recording starts when the shell is ready.` |
| `StartBuffer` | `'Set StartBuffer' is deprecated — it has no effect; leading blank frames are trimmed automatically.` |

Remove them from your tapes. `LoopOffset` is deprecated in the same way; use `EndBuffer` to hold the final
frame before a loop restarts.

## See also

- [Wait for output patterns](xref:docs.how-to.waiting) — block on a specific line instead of on general quiet
- [Pause with Sleep](xref:docs.how-to.sleeping) — fixed pauses inside the tape
- [Configuration options](xref:docs.reference.configuration-options) — every setting and its default
- [How capture finishes](xref:docs.explanation.capture-finishes) — why the settle exists and how it ends a recording
- [Duration parsing](xref:docs.reference.duration-parsing) — units and bare-number rules

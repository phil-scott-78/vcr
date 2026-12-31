---
title: "Wait for Output Patterns"
description: "Synchronize a recording with command output using Wait patterns and timeouts"
uid: "docs.how-to.waiting"
order: 2200
---

## Overview

`Wait` pauses the command loop until the terminal shows what you are waiting for. Use it to keep
your recording in step with what the program actually prints — pause until a build finishes, a
server announces it is ready, or a prompt appears asking for input — instead of guessing with a
fixed `Sleep`.

In the recording below, a small CLI does some setup work and then asks for a project name. The
tape can't type the answer until that prompt is on screen — and the setup takes an unpredictable
beat — so it `Wait`s for the prompt, types a response, and `Wait`s again for the confirmation.
Every step is synchronized to real output, with no guessed timing:

<VcrTape src="../demos/wait-pattern.svg" />

## Bare Wait: wait for the shell prompt

With no pattern, `Wait` blocks until the shell's prompt is back on screen. Each shell has a
default prompt pattern (for PowerShell, a line ending in `>`), so in a tape that types its own
commands a bare `Wait` means "wait until this command has finished and the prompt has returned".

```tape
Type "ls"
Enter
Wait        # block until the prompt reappears
```

A bare `Wait` is not an inactivity wait: it does not return just because output has gone quiet.
If the prompt never appears, it times out like any other `Wait` (see [Timeouts](#timeouts)).

In a tape that uses `Exec` there is no prompt — the shell runs the command and exits — so a bare
`Wait` there returns when the `Exec` process exits.

## Waiting for a pattern

To wait for specific output, put a regex between forward slashes:

```tape
Wait /pattern/
```

The pattern is a **.NET regex** with default options: it is **case-sensitive**, and `.` does not
match a newline. An empty pattern (`Wait //`) parses and matches immediately, so it waits for
nothing.

```tape
Wait /Complete/           # literal word
Wait /Build succeeded/    # phrase with a space
Wait /\d+ tests passed/   # number + text — matches "5 tests passed", "100 tests passed"
```

Because the match is case-sensitive, `Wait /success/` will not match `Success`. Use a character
class or alternation when case varies:

```tape
Wait /[Ss]uccess/         # matches "Success" or "success"
```

> [!TIP]
> Check the real output first, then write the smallest pattern that uniquely identifies the
> moment you want. `Wait /Build done in \d+ms/` is far more reliable than `Wait /done/`, which
> can match unrelated text that is already on screen.

## What Wait searches

`Wait` matches the pattern against the text of the **visible screen** — every row currently on
the grid. Two things follow from that:

- Text that has scrolled off the top can no longer be matched. Wait for a line that stays visible
  (a final summary line is ideal), or give the tape enough `Rows`.
- Text from an earlier command that is still on screen can match. Prefer patterns specific to the
  step you are waiting for.

The grammar accepts three scope suffixes — `Wait+Buffer` (the default), `Wait+Line`, and
`Wait+Screen` — but they currently all behave the same way and search the whole visible screen.
You can leave the suffix off.

## Timeouts

A `Wait` that never matches eventually times out. The default timeout is
[`WaitTimeout`](xref:docs.reference.configuration-options) (15s). **A timed-out `Wait` raises an
error and fails the recording**, so set a timeout that comfortably covers the slowest run.

Override the default for a single `Wait` with `@timeout`:

```tape
Wait@30s /pattern/
```

> [!CAUTION]
> A bare number in a tape `Wait@` is **seconds**, not milliseconds — `Wait@2` means 2s, not 2ms.
> This matches `Sleep` and `Type@` but is the opposite of `Set` duration values. See
> [Duration parsing](xref:docs.reference.duration-parsing) for the full set of traps.

Raise the timeout for slow operations:

```tape
Exec "docker build -t myapp ."
Wait@5m /Successfully built/       # a build can take minutes
```

To change the default for every `Wait` in a tape instead, set it once in the header (note the
explicit unit — `Set` durations parse a bare integer as days):

```tape
Set WaitTimeout 30s
```

> [!IMPORTANT]
> In an `Exec` tape, **any** `Wait` is treated as satisfied once the `Exec` process has exited,
> whether or not the pattern ever appeared. `Wait /Build succeeded/` therefore does not fail the
> recording when the build fails and exits — check the rendered output. The timeout only fires
> while the process is still running.

## Combining scope and timeout

If you do write a scope suffix, it goes before the timeout:

```tape
Wait+Screen@10s /Status: OK/
Wait@5s />\s*$/
```

## Examples

**Wait for a build, then a test run.** Type each command and wait for its result before typing
the next:

```tape
Type "dotnet build"
Enter
Wait@2m /Build succeeded/
Type "dotnet test"
Enter
Wait@3m /Passed!/                  # tests can run long
```

Don't write this as two `Exec` lines with a `Wait` between them. Every `Exec` in a tape is joined
into one command line that is launched when the recording starts, so a `Wait` placed between
`Exec` lines does not hold the second one back.

**Wait for a server to be ready:**

```tape
Exec "python -m http.server 8000"
Wait /Serving HTTP on/
```

**Wait for a full-screen app to paint:**

```tape
Exec "htop"
Wait /Load average/
```

**Chain waits across phases of one command:**

```tape
Exec "npm test"
Wait /Tests started/
Sleep 2s                           # let some progress show
Wait /Tests completed/
```

## Wait vs. Sleep

`Wait` is adaptive: it pauses for exactly as long as the command needs, up to the timeout. `Sleep`
pauses for a fixed duration regardless of what the terminal is doing. Prefer `Wait` to synchronize
with real output, and reach for [`Sleep`](xref:docs.how-to.sleeping) only for deliberate, fixed
pacing (a beat to let a viewer read the screen).

> [!NOTE]
> You do not need a `Wait` at the very end of a tape just to catch the last output. After the
> last command, VCR# waits once for the screen to go quiet before it finishes the recording. See
> [Tune capture timing](xref:docs.how-to.timing) for how that final settle works.

## See also

- [Tape syntax reference](xref:docs.reference.tape-syntax) — full grammar for `Wait` and its suffixes
- [Tune capture timing](xref:docs.how-to.timing) — the final settle and how long the last frame holds
- [Pause with Sleep](xref:docs.how-to.sleeping) — fixed pauses for deliberate pacing
- [Duration parsing](xref:docs.reference.duration-parsing) — the seconds-vs-days bare-number traps

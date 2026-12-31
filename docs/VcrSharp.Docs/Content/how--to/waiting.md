---
title: "Wait for Output Patterns"
description: "Synchronize a recording with command output using Wait patterns, scopes, and timeouts"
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
match a newline. To match a literal forward slash, escape it as `\/` (`Wait /src\/app/`). An empty
pattern (`Wait //`) is a parse error.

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

## Wait scopes

A `+Scope` suffix chooses where `Wait` looks for the pattern.

| Scope | Searches | Use it for |
|---|---|---|
| `Wait+Buffer` (default) | The rows that scrolled off the top since the previous `Wait`, plus the visible screen | Output that streams past quickly |
| `Wait+Screen` | The visible screen only | Full-screen apps, or anything painted in place |
| `Wait+Line` | Only the row the cursor is on | Checking that a prompt is back on the current line |

### Wait+Buffer (default)

A bare `Wait /pattern/` uses this scope. Because it also searches rows that have already scrolled off
the top, it finds a line from fast output even when that line is no longer on screen:

```tape
Type "npm install"
Enter
Wait@2m /added \d+ packages/      # found even if it has scrolled out of view
```

The scrolled-off part only reaches back to the previous `Wait` — each `Wait` that finishes, in any scope,
moves the starting point forward — and holds at most the last 1000 rows. Text that is still visible on
screen from before the previous `Wait` can still match, so prefer patterns specific to the step you are
waiting for.

### Wait+Screen

`Wait+Screen` searches only what is on the grid right now. Use it for full-screen apps, where the text
you care about is painted somewhere on screen rather than streamed line by line:

```tape
Exec "htop"
Wait+Screen /Load average/
```

### Wait+Line

`Wait+Line` searches only the row the cursor is on. It is the precise way to ask "is the prompt back?"
without matching a `>` somewhere else on screen:

```tape
Type "git status"
Enter
Wait+Line />\s*$/
```

## Timeouts

A `Wait` that never matches eventually times out. The default timeout is
[`WaitTimeout`](xref:docs.reference.configuration-options) (15s). **A timed-out `Wait` raises an
error and fails the recording**, so set a timeout that comfortably covers the slowest run.

Override the default for a single `Wait` with `@timeout`:

```tape
Wait@30s /pattern/
```

> [!NOTE]
> A bare number in `Wait@` is **seconds**, not milliseconds — `Wait@2` means 2s. The same holds for
> `Sleep`, `Type@`, and duration settings such as `Set WaitTimeout 30`. See
> [Duration parsing](xref:docs.reference.duration-parsing) for the full rules.

Raise the timeout for slow operations:

```tape
Exec "docker build -t myapp ."
Wait@5m /Successfully built/       # a build can take minutes
```

To change the default for every `Wait` in a tape instead, set it once in the header. It must be
greater than zero:

```tape
Set WaitTimeout 30s
```

> [!IMPORTANT]
> In an `Exec` tape, a pattern `Wait` does not sit out its timeout once the `Exec` process has
> exited. If the pattern is on screen at that point the `Wait` succeeds; if it never appeared, the
> `Wait` fails straight away and the recording stops with an error. So `Wait /Build succeeded/`
> fails the recording when the build fails and exits. A bare `Wait` is different: process exit is
> exactly what it waits for in an `Exec` tape.

## Combining scope and timeout

The scope suffix goes before the timeout:

```tape
Wait+Buffer@30s /Complete/
Wait+Line@5s    />\s*$/
Wait+Screen@10s /Status: OK/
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
- [Tune capture timing](xref:docs.how-to.timing) — how VCR# detects that output has finished, and the final-frame hold
- [Pause with Sleep](xref:docs.how-to.sleeping) — fixed pauses for deliberate pacing
- [Duration parsing](xref:docs.reference.duration-parsing) — units and bare-number rules

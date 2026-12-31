---
title: "Capture Real Command Output with Exec"
description: "Record a real command's actual output with Exec instead of simulating typed input."
uid: "docs.tutorials.exec-commands"
order: 1250
---

In this tutorial you'll record the *real* output of commands you actually run, rather than the simulated keystrokes
you used in the typing demo. With `Exec`, VCR# launches your command as the shell's foreground process and captures
exactly what it prints — perfect for accurate documentation, demos, and tutorials that show real tool behavior.

By the end you'll be able to:

1. Capture a single real command and its output with `Exec`
2. Recognize how `Exec` changes the way VCR# launches the shell
3. Run several commands in one recording
4. Hold the recording until the output you care about has appeared, using `Wait`

This tutorial takes about 15 minutes.

## Prerequisites

You should complete the [Typing Demo tutorial](xref:docs.tutorials.typing-demo) first to understand basic VCR# concepts
and the difference between simulated typing and real execution.

You'll also need:

- The .NET SDK installed (so `dotnet --version` and `dotnet build` work), or substitute commands you have on hand
- A folder that contains a .NET project to build. If you don't have one handy, create a throwaway project and work
  inside it:

  ```powershell
  dotnet new console -o ExecDemo
  cd ExecDemo
  ```

- About 15 minutes

Create the tape file and run `vcr` from inside that project folder, so `dotnet build` finds the project.

## Step 1: Capture one real command

Create a tape file called `exec-demo.tape`:

```tape
Output "exec-demo.svg"

Set Theme "Dracula"
Set Cols 80
Set Rows 12

Exec "dotnet --version"
```

> [!NOTE]
> The output path is quoted because it contains a hyphen. An unquoted path may only contain letters, digits, `_`,
> `.`, `/`, and `\`.

Record it:

```powershell
vcr exec-demo.tape
```

Open `exec-demo.svg`. Notice what's *missing*: nothing is typed. The command line `dotnet --version` never appears —
only its real output, the installed SDK version, shows up.

<VcrTape src="../demos/exec-real-command.svg" />

That's the defining behavior of `Exec`: it runs an actual program and records its actual output, with **no command
echo**. The launch line is never shown.

Notice also that the tape has no `Sleep` at the end. After the last tape command, VCR# waits for the output to go
quiet before it writes the file, so the finished output is always in the recording.

## Step 2: How Exec differs from Type

In the typing demo, `Type "..."` simulated a person pressing keys, and the typed text was visible because that *was*
the demo. `Exec` is the opposite — the command is machinery, not part of the picture, so VCR# hides it:

| | `Type "dotnet --version"` + `Enter` | `Exec "dotnet --version"` |
|---|---|---|
| Command line on screen | Yes, typed character by character | No, never echoed |
| What you see | The typing, then the output | Only the output |
| Use it when | The command *is* the demo | The output is the demo |

The presence of any `Exec` changes how VCR# launches the shell: instead of an interactive prompt that your tape types
into, the shell is started with your command as its hidden foreground process, and it exits when the command does.
Any `Type` or key commands later in the tape go to that running program.

> [!TIP]
> Don't mix paradigms by accident. If you want a visible typed command line, use `Type` + `Enter` and add **no**
> `Exec`. If you want only real output, use `Exec`.

## Step 3: Run several commands

A tape can have more than one `Exec`. Update `exec-demo.tape`:

```tape
Output "exec-demo.svg"

Set Theme "Dracula"
Set Cols 100
Set Rows 18

Exec "dotnet --version"
Exec "dotnet build"
```

Record it again:

```powershell
vcr exec-demo.tape
```

Open the SVG: the SDK version appears, followed immediately by the build output.

There is one thing to know about how this works. `Exec` lines are not run one at a time as the tape reaches them.
VCR# joins all of them into a single command line (`dotnet --version; dotnet build`) and launches it once, when the
recording starts. The commands run back to back in the same shell, so state carries over from one to the next — but a
`Sleep` placed *between* two `Exec` lines does not pause between the commands. It only delays the tape commands that
follow it.

The recording below shows the shape of such a flow — several steps advancing to a final success line. So that this
page renders the same way on every machine, it is captured from a small deterministic sample program rather than a
live `dotnet build` (whose output and timing vary), so your own output will look different. The `Exec` mechanics are
identical:

<VcrTape src="../demos/exec-progress.svg" />

## Step 4: Hold the recording until the output has appeared

By default the recording ends once the screen has been quiet for a few seconds. A build that pauses silently for
longer than that — while it restores packages, say — could be cut off early. `Wait` closes that gap: it holds the
tape until a pattern appears on screen.

Add a `Wait` after the `Exec` lines:

```tape
Output "exec-demo.svg"

Set Theme "Dracula"
Set Cols 100
Set Rows 18

Exec "dotnet --version"
Exec "dotnet build"
Wait@60s /Build succeeded/
Sleep 1s
```

Record it:

```powershell
vcr exec-demo.tape
```

The `Wait@60s /Build succeeded/` line holds the tape until the text `Build succeeded` is visible on screen,
for up to 60 seconds, and then `Sleep 1s` lets the result rest before the recording finishes. Three details matter
here:

- The pattern between slashes is a .NET regular expression and is **case-sensitive**.
- Without `@60s`, a `Wait` gives up after 15 seconds and the recording fails with a timeout error. A build can easily
  take longer than that, which is why this tape raises the limit.
- A `Wait` also returns as soon as the `Exec` command has exited, whether or not the pattern appeared. So a failed
  build does not hang the recording — but it does not fail it either. Open the SVG and check that it shows what you
  expect.

For everything else `Wait` can do, see [How to wait for output](xref:docs.how-to.waiting).

## Next steps

You've learned to:

- Capture real command output with `Exec` (no echoed launch line)
- Recognize how `Exec` presence changes the shell launch
- Run several `Exec` commands in one recording, knowing they launch together at the start
- Hold a recording until the output has appeared with `Wait`

You now know both simulated typing and real execution. A natural next project is to combine `Exec` with a static SVG to
produce an embeddable documentation figure — walk through that in
[Build a doc widget](xref:docs.tutorials.build-a-doc-widget).

## See also

- [Tape syntax reference](xref:docs.reference.tape-syntax) — every command and setting, including `Exec`, `Type`, and `Wait`
- [Build a doc widget](xref:docs.tutorials.build-a-doc-widget) — turn a real command's output into a still SVG
- [How to wait for output](xref:docs.how-to.waiting) — `Wait` patterns and timeouts in depth
- [How capture decides a recording is finished](xref:docs.explanation.capture-finishes) — why no trailing `Sleep` is needed

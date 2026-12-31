---
title: "Control Timing with Sleep"
description: "Add fixed-duration pauses and control pacing in your terminal recordings with Sleep."
uid: "docs.how-to.sleeping"
order: 2300
---

## Overview

Add fixed-duration pauses to your recordings for pacing and readability. Unlike [Wait](xref:docs.how-to.waiting), which syncs to terminal output, `Sleep` always pauses for the exact duration you give it.

## Basic Sleep syntax

```tape
Sleep <duration>
```

Write a duration as a number with a unit suffix. A bare number also parses (as seconds), but prefer the unit — see below.

### Duration units

- `ms` - Milliseconds
- `s` - Seconds
- `m` - Minutes

```tape
Sleep 500ms    # Half a second
Sleep 2s       # 2 seconds
Sleep 1m       # 1 minute
```

## The bare-number rule (and the traps it sets)

In **tape commands** — `Sleep`, `Type@speed`, and `Wait@timeout` — a bare number means **seconds**:

```tape
Sleep 1        # 1 SECOND  (same as Sleep 1s)
Sleep 0.5      # 500 milliseconds
Wait@2 /done/  # times out after 2 SECONDS
```

Three traps make an explicit unit the safer habit:

- **A decimal needs a leading digit.** `Sleep 0.5` works; `Sleep .5` is a parse error.
- **A bare number swallows a key name on the next line.** After a bare number the parser looks for a unit, so `Sleep 1` followed by a line such as `Enter` or `Down` fails with "Invalid duration unit: Enter". `Sleep 1s` has no such problem.
- **`Set` durations use a different rule.** In a `Set` value (`Set WaitTimeout 5`), a bare integer means **days**, not seconds. Always write `Set WaitTimeout 5s`. The `m` unit is also not accepted in a `Set` value (`Set WaitTimeout 2m` is a parse error) — write `120s`. See [Duration parsing](xref:docs.reference.duration-parsing) for the full rules and every affected setting.

```tape
Sleep 1s       # always safe
Enter
```

## When to use Sleep

Use `Sleep` to control pacing at three key moments:

- **After typing** - Give viewers time to read the command before pressing Enter.
- **Before important actions** - Build anticipation before key moments.
- **After output** - Let results sink in before proceeding.

```tape
Type "npm install express"
Sleep 800ms        # After typing
Enter
Wait
Sleep 2s           # After output completes
```

Here is that pacing in action — note the pause after typing and the pause between commands:

<VcrTape src="../demos/sleeping.svg" />

## Sleep vs Wait

Use `Sleep` when you know the exact duration you want to hold:

```tape
Type "# Step 1: Install dependencies"
Enter
Sleep 1s           # Fixed pause
Type "npm install"
Enter
Wait               # Wait for actual completion
```

Use [Wait](xref:docs.how-to.waiting) when you need to sync with terminal output instead of guessing a duration:

```tape
Type "dotnet build"
Enter
Wait /Build succeeded/    # Waits for a specific pattern
```

## Combining Sleep and Wait

Use both in the same recording for fine control:

```tape
Output "demo.gif"

# Show the command with a Sleep for pacing
Type "docker build -t myapp ."
Sleep 500ms
Enter

# Wait for the actual build to complete
Wait /Successfully built/

# Pause to let viewers see the result
Sleep 2s

# Continue
Type "docker run myapp"
Enter
Wait
```

## Choosing Sleep durations

Match the sleep duration to your audience and purpose:

As a starting point, 200-500ms after typing a command is enough for a viewer to register it, and 1-2s after output lets them read a few lines. Scale up for longer output or a learning audience.

> [!TIP]
> For more natural pacing, combine a slower typing speed with shorter sleeps:
>
> ```tape
> Set TypingSpeed 80ms     # Slightly slower typing
> Type "npm run test"
> Sleep 400ms              # Shorter sleep needed
> Enter
> ```

> [!TIP]
> Use consistent sleep durations for similar actions to maintain rhythm.

> [!NOTE]
> Very short sleeps may be barely noticeable in the final output: a single frame lasts `1 / Framerate` seconds, which is 20ms at the default `Framerate` of 50. See [Configuration options](xref:docs.reference.configuration-options).

## Complete example

This tutorial-style recording shows effective sleep usage end to end:

```tape
Output "tutorial.gif"
Set TypingSpeed 70ms

Type "# Let's create a new file"
Enter
Sleep 1s              # Let the comment be read

Type "touch hello.txt"
Sleep 500ms           # Pause after typing
Enter
Wait

Sleep 1s              # Pause after completion
Type "# Now let's add some content"
Enter
Sleep 1s

Type "echo 'Hello World' > hello.txt"
Sleep 500ms
Enter
Wait
```

## See also

- [Wait for output](xref:docs.how-to.waiting) — sync to terminal output instead of a fixed pause.
- [Duration parsing](xref:docs.reference.duration-parsing) — the bare-number rules and every duration setting.
- [Timing and pacing](xref:docs.how-to.timing) — tune how long VCR# waits for output to settle.

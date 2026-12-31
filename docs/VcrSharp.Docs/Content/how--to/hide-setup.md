---
title: "Hide Setup and Boilerplate"
description: "Use Hide and Show to keep noisy setup out of a recording while it still runs in the background"
uid: "docs.how-to.hide-setup"
order: 2250
---

## Overview

Most demos need scaffolding that the audience does not care about: changing directory, clearing the screen, exporting an environment variable, priming a cache, or waiting for a slow first build. `Hide` and `Show` let you run that boilerplate without it appearing in the recording, so the recording opens straight on the payoff.

```tape
Hide
# ... noisy setup runs here, but no frames are captured ...
Show
# ... the part you actually want to show ...
```

## What Hide and Show do

`Hide` pauses frame capture, and `Show` resumes it. That is all they do — everything between them is just as live as the rest of the tape, and the only thing that stops is the camera.

- **Typed commands keep executing while hidden.** `Type`, key presses, `Sleep`, and `Wait` all run normally; the shell receives every keystroke and produces output. VCR# simply does not record frames during that window.
- **The screen is not wiped.** Whatever the hidden commands printed is still on the terminal when you `Show`. Clear it yourself (for example with `clear`) before `Show` if you want a clean start.
- **The cursor is not affected.** `Hide` does not hide the cursor. Use `Set DisableCursor true` if you want no cursor in the output.
- **They take no arguments.** Both are bare commands.

> [!NOTE]
> The recording clock keeps running while hidden. Hidden time at the **start** of a tape is dropped, because the recording begins at its first captured frame. A hidden span in the **middle** of a tape is not cut out: the last frame before `Hide` stays on screen for as long as the hidden commands take, so it plays as a freeze. Keep mid-tape hidden work short.

## The pattern: Hide, Wait, Show, payoff

The reliable shape is to hide the setup, **wait for it to finish**, then show and run the interesting part. The `Wait` is the important bit: because no frames are captured while hidden, you need another way to know the setup is done before you reveal the screen — otherwise `Show` could land in the middle of half-rendered output.

```tape
Output "demo.svg"

Hide
Type "cd ~/projects/myapp"
Enter
Type "clear"
Enter
Wait                       # wait for the prompt to return on the cleared screen
Show

# The audience sees a clean prompt, then this:
Type "npm test"
Enter
Wait /passing/
```

Here is that flow recorded — the setup is invisible, and the recording opens on a clean screen ready for the real command:

<VcrTape src="../demos/hide-show.svg" />

> [!TIP]
> Use a bare [`Wait`](xref:docs.how-to.waiting) right before `Show` to block until the shell prompt is back, or a pattern `Wait /…/` when you know exactly what the setup prints. Either way, `Show` then reveals a stable screen. See [How to wait for output](xref:docs.how-to.waiting) for patterns and timeouts.

## Hiding a slow first run

A common use is warming up something slow — a first compile, a container pull, a cold cache — so the visible recording starts the moment it is fast and tidy. Type the slow step while hidden, wait for it, clear the screen, then show:

```tape
Output "build-demo.svg"

Hide
Type "dotnet build"
Enter
Wait@3m /Build succeeded/  # the cold build runs off camera
Type "clear"
Enter
Wait                       # prompt is back on a clean screen
Show

Type "dotnet run"
Enter
Wait@1m /Listening on/
```

> [!IMPORTANT]
> `Hide` and `Show` do not apply to [`Exec`](xref:docs.reference.tape-syntax). Every `Exec` line in a tape is joined into one command that is launched when the recording starts, so putting `Hide` and `Show` around an `Exec` line hides nothing. An `Exec` tape also has no shell prompt to type further commands into. To hide a setup step, type it in a tape with no `Exec`, as above. (The `Exec` launch line itself is never shown, so there is nothing to hide there.)

## Hide setup vs. capturing a single frame

`Hide`/`Show` shape an *animated* recording by leaving the setup out. If instead you only want one still frame of finished output, you have two other tools:

- [`Screenshot <path>`](xref:docs.how-to.screenshots) grabs a single frame mid-recording without affecting capture of the rest.
- `Set Mode static` with an `.svg` output emits exactly one final frame instead of an animation. See [How to build static widgets](xref:docs.how-to.static-widgets).

## The last frame is always recorded

When the command loop ends, VCR# waits for the screen to settle and appends that final screen to the recording — even if the tape is still hidden at that point. Two consequences:

- A `Hide` with no later `Show` drops the frames in between, but the recording still ends on the final screen.
- You cannot use a trailing `Hide` to keep teardown commands (`cd` back, deleting temp files) out of the recording: whatever they leave on screen becomes the last frame. End the tape on the screen you want viewers to see, and do cleanup outside the tape.

## See also

- [How to wait for output](xref:docs.how-to.waiting)
- [How to capture screenshots](xref:docs.how-to.screenshots)
- [How to build static widgets](xref:docs.how-to.static-widgets)
- [Tape syntax reference](xref:docs.reference.tape-syntax)

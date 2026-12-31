---
title: "Build a Typing Demo"
description: "Build an animated typing recording that types a command, corrects a typo, and runs it."
uid: "docs.tutorials.typing-demo"
order: 1150
---

In this tutorial, you'll build an animated recording that shows realistic terminal typing. You'll type a command with a typo, navigate back with arrow keys, fix it with Backspace, control the typing cadence, then run the corrected command. This technique is perfect for polished documentation demos. It takes about 15 minutes.

Your finished recording will:

1. Type a command that contains a typo, character by character.
2. Use arrow keys to navigate back into the line.
3. Correct the mistake with Backspace.
4. Jump to the start of the line with Home and run the command.

## Prerequisites

This tutorial assumes you have VCR# installed. If not, complete the [Getting Started](xref:docs.tutorials.getting-started) tutorial first; it takes five minutes.

You'll need a terminal and about 15 minutes.

## Step 1: Create your tape file

Create a new file called `demo.tape`:

```tape
Output "typing-demo.svg"

Set Cols 100
Set Rows 30
Set Theme "Dracula"
```

These lines set the output target and terminal appearance. The `.svg` extension means VCR# emits an animated SVG, which needs no FFmpeg. The path is quoted because it contains a hyphen; an unquoted path may only contain letters, digits, `_`, `.`, `/`, and `\`. You'll add the typing commands next.

## Step 2: Add a typing command

Add these lines to `demo.tape`:

```tape
Type "echo 'Helo, World!'"
Sleep 500ms
```

`Type` simulates a real person typing: each character is sent to the shell one at a time, so the text appears progressively in the recording rather than all at once. Because this tape has no `Exec`, VCR# launches a bare interactive shell and the line you `Type` becomes the visible command in the demo.

Run the recording:

```powershell
vcr demo.tape
```

Open `typing-demo.svg`. The text appears character by character at the default typing speed, then `Sleep 500ms` holds for half a second.

> [!NOTE]
> Always write the unit on a duration: `Sleep 500ms`, `Sleep 1s`. A bare number in `Sleep` or `Wait@` is read as **seconds**, not milliseconds, and a bare `Sleep 1` followed by a key line such as `Enter` fails to parse. See [Duration Parsing](xref:docs.reference.duration-parsing) for the full set of traps.

Notice the typo: "Helo" instead of "Hello". You'll fix it by simulating realistic editing in the next step.

## Step 3: Navigate and edit

Replace the contents of `demo.tape` with this. It moves the cursor back into the word, deletes the wrong character, and retypes so "Helo" becomes "Hello":

```tape
Output "typing-demo.svg"

Set Cols 100
Set Rows 30
Set Theme "Dracula"

Type "echo 'Helo, World!'"
Sleep 500ms
Left 9
Sleep 300ms
Backspace
Sleep 100ms
Type "lo"
Sleep 500ms
Home
Sleep 300ms
Enter
Sleep 1s
```

Run the recording again:

```powershell
vcr demo.tape
```

Open the SVG and watch the edit play out. The cursor walks back nine columns with `Left 9` (a special key followed by a repeat count), deletes the stray `o` with `Backspace`, types `lo` to complete "Hello", then jumps to the start of the line with `Home` before `Enter` runs the command.

The `Sleep` commands create natural pauses. A real person pauses to think while navigating and editing, and those small gaps make the recording feel human rather than robotic.

Here is the rendered result. (This sample was rendered with the Monokai theme you switch to in Step 5; yours is still Dracula at this point.)

<VcrTape src="../demos/typing-edits.svg" />

> [!TIP]
> Special keys such as `Left`, `Backspace`, and `Down` accept a trailing repeat count (`Left 9`, `Backspace 5`). That is shorter and clearer than writing the same key nine times. Modifier chords such as `Ctrl+C` do not take a repeat count. See [Keyboard Input](xref:docs.how-to.keyboard-input) for chords and modifiers.

## Step 4: Control the typing speed

The default per-character cadence is `TypingSpeed 60ms`. You can change it globally for the whole tape, or override it for a single `Type` command.

### Set the global cadence

Add a `Set TypingSpeed` line to the header of `demo.tape`, next to the other `Set` lines, to slow everything down:

```tape
Set TypingSpeed 120ms
```

Run `vcr demo.tape` again and the whole line is typed at half the default pace.

> [!IMPORTANT]
> `TypingSpeed` is the one duration setting where a **bare number means milliseconds** (`Set TypingSpeed 120` is 120 ms), unlike other `Set` durations where a bare integer is parsed as days. Writing `120ms` is still the clearest choice. See [Duration Parsing](xref:docs.reference.duration-parsing).

### Override a single command with `Type@speed`

You don't have to change the whole tape to vary the pace. Append `@speed` to a single `Type` (or a special key) to override `TypingSpeed` for just that command. This is great for typing fast prose but slowing down on the part you want the viewer to notice. For example, two consecutive `Type` lines can build one command line at two different speeds:

```tape
Type@30ms "git commit -m "
Type@200ms "\"the important bit\""
```

These two lines are an illustration, not part of your `demo.tape`. To try the override in your own tape, change the correction in Step 3 from `Type "lo"` to `Type@200ms "lo"` so the fix is typed slowly.

In a `Type@speed` override, a bare number is read as **seconds**, so `Type@0.5 "slow"` types each character half a second apart. The number needs a leading digit (`0.5`, not `.5`). Use `ms` when you mean milliseconds.

Here is a recording that types one command at the tape's `TypingSpeed` and the next with a slower `Type@180ms` override:

<VcrTape src="../demos/typing-speed.svg" />

> [!TIP]
> `@speed` works on special keys too: `Backspace@200ms 5` waits 200 ms (plus a small fixed key pace of about 24 ms) between repeats. Modifier chords are different — they take neither `@speed` nor a repeat count, so `Ctrl+C@200ms` is a parse error.

## Step 5: Customize the theme

Change the visual appearance by updating the theme line:

```tape
Set Theme "Monokai"
```

Run the recording once more:

```powershell
vcr demo.tape
```

Open the new SVG and compare it to the previous one. The terminal now uses Monokai's palette instead of Dracula's. Theme names are case-insensitive, but spacing matters (`"One Dark"`, not `"OneDark"`); an unknown name silently falls back to the `Default` theme. See [Choose and Apply a Theme](xref:docs.how-to.themes) for the full list.

## What you learned

You now know how to:

- Type commands character by character with `Type`.
- Navigate and edit a line with arrow keys, `Backspace`, and `Home`, using a repeat count to keep tapes short.
- Control the per-character cadence with `Set TypingSpeed` and override it for one command with `Type@speed`.
- Switch the terminal theme.

Your typing demo technique is ideal for documentation, but what if you want to capture real program output instead of typed text? The [Capture Real Command Output with Exec](xref:docs.tutorials.exec-commands) tutorial shows you how with `Exec`.

## Complete tape

Here is the full `demo.tape` file, with the slower global cadence from Step 4 and the Monokai theme from Step 5:

```tape
Output "typing-demo.svg"

Set Cols 100
Set Rows 30
Set Theme "Monokai"
Set TypingSpeed 120ms

Type "echo 'Helo, World!'"
Sleep 500ms
Left 9
Sleep 300ms
Backspace
Sleep 100ms
Type "lo"
Sleep 500ms
Home
Sleep 300ms
Enter
Sleep 1s
```

## See also

- [Keyboard Input](xref:docs.how-to.keyboard-input)
- [Getting Started](xref:docs.tutorials.getting-started)
- [Duration Parsing](xref:docs.reference.duration-parsing)

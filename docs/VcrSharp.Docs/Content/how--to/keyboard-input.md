---
title: "Use Keyboard Shortcuts and Special Keys"
description: "Drive a shell or TUI with special keys, repeat counts, and modifier chords"
uid: "docs.how-to.keyboard-input"
order: 2700
---

## Overview

Beyond plain `Type`, VCR# can press named keys, repeat them, and send modifier chords. Every key and chord is written as the standard raw terminal byte sequence, so input reaches your shell or TUI exactly as if you had typed it.

This guide covers special keys, trailing repeat counts, the `@speed` modifier on repeats, modifier chords, and driving a TUI selection with arrows and `Enter`. For the complete grammar, see the [tape syntax reference](xref:docs.reference.tape-syntax).

## Special keys

Press a named key on its own line:

```tape
Enter           # Enter / Return
Backspace       # Delete the previous character
Tab             # Tab
Escape          # Escape
Space           # Space bar
Delete          # Delete the character at the cursor
Insert          # Toggle insert mode
```

Navigation keys work the same way:

```tape
Up              # Cursor up one line
Down            # Cursor down one line
Left            # Cursor left one character
Right           # Cursor right one character
Home            # Start of line
End             # End of line
PageUp          # Page up
PageDown        # Page down
```

## Repeat counts

Add a trailing integer to press a key several times in a row instead of repeating the line:

```tape
Backspace 5     # Press Backspace 5 times
Down 3          # Press Down 3 times
Left 10         # Move left 10 characters
```

### @speed paces only the gap between repeats

A key accepts an `@speed` modifier, but it paces only the delay *between* repeated presses. With a count of `1` it has no effect, and there is never a delay before the first press:

```tape
Down@100ms 3    # Press Down, wait 100ms, press, wait 100ms, press
Down@100ms      # Identical to plain `Down` — count is 1, so @speed does nothing
```

> [!NOTE]
> A bare number on `@speed` means seconds: `Down@.5` is 500ms and `Down@2` is 2 seconds. See [duration parsing](xref:docs.reference.duration-parsing).

Slowing the gap between presses lets a selection visibly walk down a menu instead of jumping. Without `@speed`, repeats are spaced by the session's `TypingSpeed`.

`@speed` comes from `Type`, where it sets the per-character delay. This demo shows it there (`Type@180ms` against the default cadence); on a special key the same modifier spaces the repeats:

<VcrTape src="../demos/typing-speed.svg" />

## Modifier chords

Combine `Ctrl`, `Alt`, and `Shift` (in any order) with a final letter or special key:

```tape
Ctrl+C          # Interrupt / cancel
Ctrl+D          # EOF / exit
Ctrl+L          # Clear screen
Ctrl+A          # Jump to line start
Ctrl+E          # Jump to line end
Ctrl+W          # Delete the previous word
Ctrl+U          # Delete to line start
Alt+Backspace   # Delete the previous word
Shift+Tab       # Reverse tab
Ctrl+Alt+Shift+Tab
```

Each chord is emitted as the terminal escape sequence the application expects — `Ctrl+Right`, for example, sends `ESC[1;5C`.

> [!IMPORTANT]
> Modifier chords take **no** `@speed` modifier and **no** repeat count. They are a single press. To send `Ctrl+C` twice, write the line twice; to pace presses, put a `Sleep` between them.

<VcrTape src="../demos/keyboard-modifiers.svg" />

### Interrupt a running command with Ctrl+C

`Ctrl+C` interrupts the foreground process, just as it would at a real terminal:

```tape
Type "ping 127.0.0.1"
Enter
Sleep 4s
Ctrl+C          # Stop the ping
Wait            # Wait for the shell prompt to come back
```

## Drive a TUI selection with arrows and Enter

Most interactive prompts respond to arrow keys to move a selection and `Enter` to confirm. Launch the app with [`Exec`](xref:docs.tutorials.exec-commands), [`Wait`](xref:docs.how-to.waiting) for each prompt to appear, then move and confirm. A `Wait /pattern/` fails the recording if the app exits before the pattern shows up, so a typo in a pattern surfaces as an error instead of a silently wrong demo:

```tape
Exec "npm create vite@latest"
Wait /Project name/
Type "my-app"
Enter
Wait /framework/
Down 2          # Move the selection down to React
Enter
Wait /variant/
Down 1          # Move down to TypeScript
Enter
Wait            # In an Exec tape, a bare Wait returns when the process exits
```

Here two `Down` presses and an `Enter` drive a real selection prompt:

<VcrTape src="../demos/prompt-nav.svg" />

Because each key needs the app to redraw before the next one lands, lean on `Wait` between prompts. VCR# already paces keystrokes roughly 24ms apart, but a busy TUI can need more — add a short `Sleep` between a move and a confirm if the selection lags:

```tape
Down            # Move the selection
Sleep 100ms     # Give the TUI time to redraw
Enter           # Confirm
```

Plain shell line editing follows the same pattern — move the cursor with arrows, then edit in place:

```tape
Type "echo 'Helo, World!'"
Sleep 300ms
Left 9          # Move back to the typo
Backspace       # Delete the stray 'o'
Type "lo"       # Type 'lo' to make 'Hello'
Enter
Wait
```

<VcrTape src="../demos/typing-edits.svg" />

## String quoting

Double quotes support escape sequences:

```tape
Type "First line\nSecond line"        # \n = newline
Type "Tab\there"                      # \t = tab
Type "Quote: \"Hello\""               # \" = literal quote
Type "Backslash: \\"                  # \\ = literal backslash
```

Single quotes and backticks are literal:

```tape
Type 'No escape sequences: \n \t'     # Typed literally
Type `Also literal: \n`               # Typed literally
```

For Windows paths, use single quotes or escape the backslashes:

```tape
Type 'C:\Users\Alice\Documents'       # Single quotes: literal
Type "C:\\Users\\Alice\\Documents"    # Double quotes: escaped
```

## Troubleshooting

**A TUI ignores a key.** The application may not have finished redrawing. Add a brief `Sleep`, or a `Wait /pattern/` for text the redraw produces, before the next key.

**Arrow keys do nothing in a TUI.** Make sure the app has fully started before sending arrows — `Wait` for its prompt or menu first, so the keys land in the running app rather than the shell.

**Special characters look wrong.** A backslash in a double-quoted string starts an escape. Escape it (`\\`) or switch to single quotes — see [String quoting](#string-quoting) above.

**A chord fails to parse.** Modifier chords take no repeat count or `@speed` (`Ctrl+C 2` is an error). Write the line twice.

## See also

- [Type a Command Demo](xref:docs.tutorials.typing-demo)
- [Tape Syntax Reference](xref:docs.reference.tape-syntax)
- [Wait for Output](xref:docs.how-to.waiting)
- [Duration Parsing](xref:docs.reference.duration-parsing)

---
title: "How VCR# Records Your Keystrokes"
description: "Why interactive recording captures input the same way in every shell, and how keystrokes become tape commands"
uid: "docs.explanation.interactive-recording"
order: 3200
---

## Recording is playback in reverse

Most of VCR# sends input *into* a terminal: a tape's `Type` and `Key` commands travel over a
pseudo-terminal to reach a real shell, whose output is parsed back into a cell grid and rendered (see
<xref:docs.explanation.browserless-engine>). Interactive recording runs that pipeline backwards: you
type into the terminal, and VCR# writes down what you did.

The result is a `.tape` file you can replay, edit, and render. You author it by performing the demo
instead of scripting it. The [how-to guide](xref:docs.how-to.record-interactively) covers the workflow;
this page explains how the capture works and why it behaves the way it does.

## Listening at the input layer

When you run `vcr record`, the `InteractiveRecorder` launches your shell over an in-process
pseudo-terminal. It is the same kind of PTY the playback engine uses, driven by your keyboard instead of
a tape. It then puts the **host console** into raw, VT pass-through mode (console-mode flags on Windows;
`stty raw -echo < /dev/tty` on Unix) so that every byte you type goes straight through to the shell
without the console swallowing, echoing, or line-buffering it.

From there, two pump threads run side by side:

- **Output pump**: reads the shell's output from the PTY and writes it to your real stdout. The live
  session looks normal because it is your shell: you see the prompt, your typing echoed back, colors,
  autosuggestions, and TUI redraws in real time.
- **Input pump**: reads your keystrokes from stdin and forwards them to the PTY so the shell receives
  them. As it does, it records each read chunk as a timestamped `InputEvent`.

That stream of `(bytes, time)` events is all a recording is built from. VCR# never inspects what the
shell printed back, only what you sent.

## Why multi-byte keystrokes stay intact

A single keypress is not always a single byte. The Up arrow sends `ESC [ A`, `Alt+x` sends `ESC x`,
`Ctrl+C` sends the single byte `0x03`. Because the input pump records **one read chunk per keystroke**, a
multi-byte sequence like an arrow key or an `Alt`-chord arrives whole, in one event. The escape sequence
is never split across two events, so the converter that runs afterward always sees a complete sequence
and emits one `Up`, not three unrelated fragments.

## Why it works in every shell

Keystrokes are the same in every shell. The byte a terminal sends when you press `Ctrl+C` is `0x03`
whether the shell behind it is PowerShell, cmd, bash, zsh, or fish. Shell *output* (prompts, colors,
autosuggestions, history redraws) differs between shells and is hard to parse. Because VCR# captures
input and never parses output, the same capture-and-translate logic produces correct tapes in all of
them.

VHS, the project that inspired VCR#, records its sessions through a Unix pseudo-terminal with cleanup
tuned for bash, so its `record` command effectively only works there. VCR# has nothing shell-specific in
the capture path, so interactive recording works the same in PowerShell on Windows as it does in bash on
Linux.

## From keystrokes to tape commands

Once you end the session (with `exit` or `Ctrl+D`), `InputToTapeConverter` translates the captured stream
into tape commands:

- Runs of printable characters become a single `Type "..."`.
- Recognized control bytes and escape sequences become the matching `Key` or modifier command
  (`Enter`, `Up`, `Ctrl+C`, `Shift+Tab`, and so on). Identical consecutive keys are grouped (`Up 3`).
- Pauses between keystrokes (about a third of a second or longer) become `Sleep` commands.
- The `exit` (or `Ctrl+D`) you used to end the session is recognized and dropped.

The converter is a pure function over the `InputEvent` stream and has no knowledge of which shell
produced the keystrokes.

### Timing comes from real pauses

Because every captured keystroke carries a timestamp, the `Sleep` commands reflect how long you paused:
a two-second pause to read output becomes `Sleep 2s`, and a quick double-tap of the arrow key gets no
`Sleep` at all. Very long pauses are capped at ten seconds, and the pause just before the final `exit` is
dropped along with it. A recorded tape therefore replays at roughly the pace you performed it.

### Modifiers and special keys

Modifier chords come straight from their byte forms: `Ctrl+C` from `0x03`, `Shift+Tab` from `ESC [ Z`,
`Alt+Enter` from an `ESC`-prefixed sequence. The converter maps these to the same chord syntax you would
write by hand, so a recorded tape reads like one you authored.

## What this means in practice

- `vcr record` produces a tape file, not a video. Add an `Output` line and replay with `vcr <tape>` to
  render it.
- Recording runs a live shell and waits for you, so it cannot run unattended in CI. For non-interactive
  capture of a single command, use `vcr snap` or `vcr capture`.
- Your `--cols`, `--rows`, `--font-size`, and `--theme` choices are written into the generated tape's
  `Set` header. They configure playback, not the live session.
- A recorded tape is a starting point. It captures everything you did, including typos and pauses, so
  you will usually edit it afterward.

## See also

- [Record a session interactively](xref:docs.how-to.record-interactively): the step-by-step `vcr record` workflow.
- [Record and replay a session](xref:docs.tutorials.record-and-replay): a guided tutorial that records a live shell, then renders the captured tape.

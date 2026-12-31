---
title: "Getting Started"
description: "Record your first terminal recording with VCR# in about five minutes — no browser, no extra tools."
uid: "docs.tutorials.getting-started"
order: 1000
---

In this tutorial you create your first terminal recording with VCR#. You install the tool, write a short tape
file, validate it, and run it to produce an animated SVG of a shell command. It takes about five minutes, and
every step succeeds.

By the end you have an SVG showing `Hello, VCR#!` appearing in a terminal.

> [!NOTE]
> This first recording needs **no browser and no extra tools**. VCR# runs the shell in-process and renders SVG
> directly, so all you need is the .NET SDK. FFmpeg comes later, only if you want a GIF or video.

## Install VCR#

VCR# ships as a .NET global tool. You need the **.NET 10 SDK** installed (the `dotnet tool` command is part of the SDK), then:

```powershell
dotnet tool install --global vcr
```

That's everything you need for SVG output. (FFmpeg is only required later for GIF, MP4, or WebM — see the final
step.)

Verify the install by listing the built-in themes:

```powershell
vcr themes
```

You should see a table of theme names with their background and foreground colors, including `Dracula`, which you
use next. If `vcr` isn't found, confirm the .NET tools directory is on your `PATH` and try a new shell.

## Write the tape

A *tape* is a small script that tells VCR# what to type and record. Create a file named `demo.tape` with this
content:

```tape
Output demo.svg

Set Cols 80
Set Rows 20
Set Theme "Dracula"

Type "echo 'Hello, VCR#!'"
Enter
Sleep 1s
```

Each line, briefly:

- `Output demo.svg` — the file VCR# will write (SVG, so no FFmpeg needed).
- `Set Cols 80` / `Set Rows 20` — the terminal size: 80 columns by 20 rows.
- `Set Theme "Dracula"` — the color scheme.
- `Type "echo 'Hello, VCR#!'"` — types the command, character by character.
- `Enter` — presses Enter to run it.
- `Sleep 1s` — pauses one second so the output stays on screen.

> [!TIP]
> `Set` lines must appear before any action command like `Type` or `Enter`. The blank lines are optional — they
> just group the settings apart from the actions.

## Validate the tape

Before recording, check that the tape parses cleanly:

```powershell
vcr validate demo.tape
```

`validate` parses the tape, resolves any config, and checks the settings, then prints a table of command counts —
but records nothing. It's your safety net: if you mistyped a command or setting name, or gave a setting a value
that can't work, you get a clear error (often with a "Did you mean…?" suggestion) in a second, instead of waiting
for a recording to fail. When the table prints with no errors, the tape is ready to run.

## Run it

Now run VCR# against the tape:

```powershell
vcr demo.tape
```

VCR# launches a real shell in-process, types your commands, records the output, and writes `demo.svg`. There's
no browser to start and nothing to encode for SVG. After the last command VCR# waits for the output to go quiet —
about five seconds by default — before it writes the file, so the command takes a few seconds longer to run
than the recording lasts. That wait is not part of the recording, which ends about a second after the output
appears.

## View the result

Open `demo.svg` in any browser or image viewer. You see the command typed out and its result appear, like this:

<VcrTape src="../demos/hello-world.svg" />

The recording plays back in three beats: an empty terminal, the command typed character by character, and then the
`Hello, VCR#!` output. That character-by-character typing is what gives the recording its live, terminal-session
feel.

## Next: render a GIF

To produce a GIF instead, change one line in `demo.tape`:

```tape
Output demo.gif
```

Then run `vcr demo.tape` again to write `demo.gif`.

> [!NOTE]
> GIF, MP4, and WebM output is encoded with **FFmpeg**, so it must be installed and on your `PATH` for those
> formats. SVG and PNG need nothing extra.

## See also

- [Build a typing demo](xref:docs.tutorials.typing-demo) — build a richer demo with navigation and editing.
- [Capture real command output with Exec](xref:docs.tutorials.exec-commands) — record what a real command prints.
- [Quick capture](xref:docs.how-to.quick-capture) — record a one-off command without writing a tape.
- [Tape syntax reference](xref:docs.reference.tape-syntax) — the full list of tape commands.
- [CLI commands reference](xref:docs.reference.cli-commands) — every `vcr` verb and its options.

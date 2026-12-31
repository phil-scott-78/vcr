---
title: "Share Settings with vcr.toml Presets"
description: "Hoist repeated Set blocks into a shared vcr.toml preset, then apply it with Use"
uid: "docs.how-to.presets"
order: 2550
---

## Overview

If you maintain a folder of tapes that all start with the same `Set Theme …`, `Set Cols …`,
`Set Padding …` block, you can hoist those lines into a single `vcr.toml` and reference them with
`Use`. Each tape shrinks to the parts that are actually unique, and a settings change happens in one
place instead of across every file.

This guide shows how to build a preset, apply it, inherit one preset from another, derive output
paths from it, share command macros, and generate a `vcr.toml` automatically from tapes you already
have.

For the complete file format, see [the vcr.toml reference](xref:docs.reference.vcr-toml). For the
`Use`, `Run`, and `Exec` grammar, see [the tape syntax reference](xref:docs.reference.tape-syntax).

## How vcr.toml is discovered

VCR# walks **up** from each tape's directory looking for a file literally named `vcr.toml`. Put one
at the root of your docs or samples folder and every tape underneath it shares the same presets — no
flag or path argument required.

## 1. Create a preset

Add a `[preset.NAME]` section. Every key inside it is a setting, using the same names as a tape
`Set` (see [the configuration options reference](xref:docs.reference.configuration-options)). Put a
`vcr.toml` next to your tapes:

```toml
[preset.doc]
theme = "One Dark"
cols = 82
padding = 20
transparentBackground = true
endBuffer = 5s
outDir = "assets"          # Output becomes assets/<tape>.svg
```

> [!NOTE]
> Preset values use TOML types: quoted strings, `true`/`false`, durations (`5s`, `250ms`, `1.5m`),
> or a bare number/word. This is a deliberate TOML **subset** — no arrays, inline tables, or dotted
> keys beyond the section header. A bare number on a duration setting means seconds (milliseconds for
> `typingSpeed`), the same as a tape `Set` — see [Duration parsing](xref:docs.reference.duration-parsing).

> [!CAUTION]
> An unknown setting key fails only at **resolve time** — that is, when a tape actually `Use`s the
> preset, not when the file is parsed. A preset nobody uses can hide a typo'd key indefinitely.
> Preset values are range-checked at the same point, along with the tape's own settings.

## 2. Replace the repeated Set lines with Use

A tape that used to open with a wall of `Set` commands:

```tape
Set Theme "One Dark"
Set Cols 82
Set Padding 20
Set TransparentBackground true
Set EndBuffer 5s
Output assets/hello.svg

Type "echo hello"
Enter
Wait
```

collapses to:

```tape
Use doc
Output assets/hello.svg

Type "echo hello"
Enter
Wait
```

`Use doc` pulls in every setting from `[preset.doc]`. The preset is resolved before recording, so the
engine sees the same primitive commands either way.

> [!TIP]
> A tape's own `Set` always **overrides** the preset. Keep shared defaults in the preset and put
> per-tape exceptions in the tape:
>
> ```tape
> Use doc
> Set Cols 120     # this tape needs a wider grid; everything else comes from doc
> ```
>
> You can also `Use` more than one preset; when keys conflict, the **later** `Use` wins.

## 3. Inherit from another preset

Set `inherits` to build a variant on top of an existing preset. This key is fully implemented:
the parent applies first (**base-first**), so the child only lists what it changes. Inheritance
chains are cycle-detected, so a preset that (directly or indirectly) inherits itself is an error
rather than a hang.

```toml
[preset.doc]
theme = "One Dark"
cols = 82
padding = 20
outDir = "assets"

[preset.landing]
inherits = "doc"
fontSize = 13
output = "assets/{name}.png"
```

`Use landing` resolves `doc` first, then applies `landing` on top — so a landing tape gets the doc
theme, cols, and padding plus a smaller font and a PNG output.

## 4. Derive Output paths from the preset

You can drop `Output` from the tape entirely and let the preset supply it. Two keys do this, and
both are fully implemented:

- **`outDir`** — Output becomes `{outDir}/{basename}.svg`, where `{basename}` is the tape's file
  name without extension. The extension is **always `.svg`** — there is no placeholder and no way to
  change it through `outDir`.
- **`output`** — an explicit template with **any** extension you like. It honors only `{name}` (the
  tape basename), e.g. `output = "assets/{name}.png"` or `output = "out/{name}.gif"`.

Within a single preset, `outDir` and `output` are **mutually exclusive** — declaring both is not a
merge; **`output` always wins**, whichever order they are written in. Across presets the later one
wins: a child preset's `output`/`outDir` replaces its parent's, and with several `Use` lines the last
preset that declares either key decides.

A derived path is used only when the tape has no `Output` of its own; an explicit `Output` in the
tape switches the derived one off.

With `outDir = "assets"` in `[preset.doc]`, a tape named `hello.tape` writes to `assets/hello.svg`
with nothing but:

```tape
Use doc

Type "echo hello"
Enter
Wait
```

> [!NOTE]
> Prefer `.svg` for these defaults — SVG output needs no FFmpeg. FFmpeg is required only when an
> output is `.gif`, `.mp4`, or `.webm`. See [the output formats reference](xref:docs.reference.output-formats).

## 5. Share commands with Run and Exec macros

Two pieces of tape sugar keep the action part of your tapes short.

**`Run "command"`** is shorthand for `Type "command"` + `Enter` + a bare `Wait`. That `Wait` blocks
until the shell prompt returns and fails the recording if it has not within `WaitTimeout` (15s by
default), so raise `WaitTimeout` for slow commands. So instead of:

```tape
Type "dotnet build"
Enter
Wait
```

write:

```tape
Run "dotnet build"
```

**`Exec macroName arg`** expands a `[macro]` template from `vcr.toml`. Define the macro once:

```toml
[macro]
showcase = "dotnet run --no-build showcase {0}"
```

Then call it from any tape:

```tape
Use doc
Exec showcase widgets
```

That runs `dotnet run --no-build showcase widgets` as the recording's hidden foreground process,
launched once at startup (if a tape has several `Exec` lines they are joined with `; ` into that one
launch command). The template understands two placeholders:

- `{0}` — the macro argument. If you omit the argument it falls back to the tape basename.
- `{name}` — always the tape basename.

The argument may be a **quoted string** to pass multiple tokens as one argument
(`Exec showcase "two words"`). Like presets, macros are expanded before recording — the engine never
sees them.

## 6. Generate vcr.toml from existing tapes

If you already have a directory of tapes with duplicated `Set` blocks, let VCR# build the `vcr.toml`
for you. `vcr migrate` mines the shared settings, writes a preset, and rewrites each tape to `Use` it.
See [the migrate guide](xref:docs.how-to.migrate) for a full walkthrough.

It is a **dry run by default** — it prints what it would do and changes nothing:

```powershell
vcr migrate ./tapes
```

Review the plan, then apply it with `--write`:

```powershell
vcr migrate ./tapes --write
```

Useful options:

- `--preset NAME` — name the generated preset (default `doc`).
- `--threshold FRACTION` — the fraction of tapes that must share a setting before it is hoisted
  (default `0.6`).
- `-r` / `--recursive` — also process tapes in subdirectories.

```powershell
vcr migrate ./tapes --write --preset landing --threshold 0.75 -r
```

Migration proves equivalence: each rewritten tape resolves to the same realized config and the same
action sequence as before. It also modernizes any legacy `StaticOutput`/`FitToContent` settings into
`Mode`/`Size`.

For every flag and its default, see [the CLI commands reference](xref:docs.reference.cli-commands).

## See also

- [vcr.toml reference](xref:docs.reference.vcr-toml) — the full file format, including `inherits`,
  `outDir`, `output`, and `[macro]`.
- [Generate a preset with migrate](xref:docs.how-to.migrate) — mine existing tapes into a shared `vcr.toml`.
- [Override settings per run](xref:docs.how-to.cli-overrides) — `--set` and `-o` overrides without editing files.

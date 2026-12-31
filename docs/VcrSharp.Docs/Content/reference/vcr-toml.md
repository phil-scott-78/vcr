---
title: "vcr.toml and Presets Reference"
description: "Reference for the vcr.toml config file: preset and macro sections, discovery, value types, placeholders, and resolution rules."
uid: "docs.reference.vcr-toml"
order: 4250
---

## Overview

`vcr.toml` is an optional config file that lets multiple tapes share `Set` values, output
locations, and reusable `Exec` command templates. A tape opts in with [`Use`](xref:docs.reference.tape-syntax)
(for presets) and the macro form of [`Exec`](xref:docs.reference.tape-syntax) (for macros).

Presets and macros are **expanded before recording**: `Use`, the `Exec` macro form, and `Run` are
rewritten into plain `Set`, `Output`, `Exec`, `Type`, key, and `Wait` commands.

For a task-oriented walkthrough, see [the presets how-to guide](xref:docs.how-to.presets). To
generate a `vcr.toml` from existing tapes, see [`vcr migrate`](xref:docs.reference.cli-commands).

## Discovery

VCR# locates `vcr.toml` by **walking up** the directory tree from the tape file's directory until it
finds a file named exactly `vcr.toml`. The first one found is used; files further up are not merged.

If no `vcr.toml` is found, a `Use` fails with `'Use NAME' but no vcr.toml was found above this tape`,
and a macro `Exec` fails as an unknown macro.

## File format

`vcr.toml` is a deliberate **TOML subset**, read line by line.

- Two section kinds only: `[preset.NAME]` and `[macro]`. Section names are case-insensitive.
- Each other line is `key = value`. Keys are **case-insensitive**; if a key is repeated in a section, the last value wins.
- `#` starts a comment, on its own line or after a value. A `#` inside a quoted string is kept.
- Blank lines are ignored.
- **Not supported:** arrays, inline tables, dotted keys, multi-line strings, and escape sequences.

### Value types

| Value | Example | Notes |
| --- | --- | --- |
| Quoted string | `theme = "one dark"` | `"…"`, `'…'`, or `` `…` ``. The contents are taken literally — there is **no escape processing**, so `"C:\\out"` keeps both backslashes. |
| Boolean | `transparentBackground = true` | `true` / `false`, case-insensitive. |
| Duration | `waitTimeout = 5s` | Unquoted number plus `ms`, `s`, or `m`. |
| Number or bare word | `cols = 82`, `mode = static`, `size = fit-height` | Kept as written and converted when the setting is applied. Unlike a tape, a hyphenated bare word needs no quotes. |

A number with no unit given to a duration setting follows the tape `Set` rules (a bare integer is
**days**; `typingSpeed` is milliseconds), and a quoted duration such as `"5s"` fails when applied.
See the [duration parsing reference](xref:docs.reference.duration-parsing).

### File errors

These are reported as a config error, with the file and line, for any tape that discovers the file:

| Problem | Example |
| --- | --- |
| Section header without a closing `]` | `[preset.doc` |
| A section that is not `[preset.NAME]` or `[macro]` | `[settings]` |
| `[preset.]` with no name | `[preset.]` |
| A `key = value` line before any section | |
| A line with no `=`, or nothing before the `=` | `cols 82` |

## `[preset.NAME]` sections

A `[preset.NAME]` section declares a named preset. `NAME` is **case-insensitive** and may be quoted
(`[preset."my doc"]`). Repeated `[preset.NAME]` headers with the same name **merge** into one preset.

### Special keys

Three keys inside a preset are not settings — they control inheritance and output derivation.

| Key | Purpose |
| --- | --- |
| `inherits` | Name of a parent preset to apply first. The parent's keys are applied, then this preset's keys override them. An inheritance cycle or an unknown parent is an error. |
| `outDir` | Derives the tape's Output as `{outDir}/{name}.svg`, where `{name}` is the tape's file name without extension. The extension is always `.svg`. |
| `output` | Explicit output template, e.g. `"assets/{name}.png"`. `{name}` is replaced with the tape's file name without extension. Any extension is allowed. |

- **Within one preset, `output` always beats `outDir`**, whichever line comes first.
- **Across presets** — a parent and child linked by `inherits`, or several `Use` lines — the preset applied later replaces whatever an earlier one declared, whether that was `outDir` or `output`.
- The derived path is used only when the tape has **no `Output` line of its own**.
- The derived path is used as written, so a relative path resolves against the directory `vcr` is run from — not the directory containing `vcr.toml` or the tape.

### Setting keys

Every key other than `inherits`, `outDir`, and `output` is a **setting**, using the same names as
the tape `Set` command (see [the configuration options reference](xref:docs.reference.configuration-options)).

Setting **names** are checked only when a tape `Use`s the preset: an unknown key then fails with
`Preset 'NAME' sets unknown setting 'KEY'`, both in `vcr validate` and when recording. An unknown
key in a preset that no tape uses is never reported. Setting **values** are not checked at this
stage; they are applied exactly as a tape `Set` would be.

## `[macro]` section

The `[macro]` section holds `name = "template"` entries that back the macro form of `Exec`. Macro
names are case-insensitive. A tape references one with `Exec name arg`, which expands the named
template into a literal `Exec` command. The argument may be a quoted string to pass several words
(`Exec build "--config Release"`). An unknown macro name is an error.

| Placeholder | Expands to |
| --- | --- |
| `{0}` | The `Exec` argument, or the tape's file name without extension when no argument is given. |
| `{name}` | The tape's file name without extension. |

For example, with `showcase = "dotnet run --no-build showcase {0}"` in `[macro]`, a tape line of
`Exec showcase demo` expands to `Exec "dotnet run --no-build showcase demo"`.

> [!CAUTION]
> Line breaks in a tape are not significant. A macro `Exec` with **no** argument takes the next bare
> word or string as its argument, including a special key on the following line: `Exec showcase`
> followed by `Enter` runs the macro with the argument `Enter`. Rely on the fallback only when the
> next token is a keyword command (`Type`, `Sleep`, `Set`, …) or the end of the tape.

## Placeholders at a glance

| Context | `{0}` | `{name}` |
| --- | --- | --- |
| `[macro]` template | argument, or tape name when omitted | tape name |
| preset `output` template | not substituted | tape name |
| preset `outDir` | not substituted | not substituted; always `{outDir}/<tape name>.svg` |

## Resolution rules

- **Inheritance is base-first.** A preset's `inherits` chain is applied from the root parent down.
- **Later `Use` wins.** When two applied presets set the same key, the one applied later wins.
- **The tape's own `Set` wins** over any preset value for the same setting.
- **CLI `--set` wins** over both.
- **Output derivation** follows the rules under [Special keys](#special-keys). An explicit `Output`
  line in the tape suppresses it; `-o` on the command line adds to it.

## Example

```toml
[preset.doc]
theme = "one dark"
cols = 82
transparentBackground = true
outDir = "assets"               # Output becomes assets/<tape>.svg (always .svg)

[preset.landing]
inherits = "doc"
fontSize = 13
output = "assets/{name}.png"    # {name} = tape file name without extension

[macro]
showcase = "dotnet run --no-build showcase {0}"   # {0} = the Exec argument
```

Given this config:

- A tape with `Use doc` gets the `doc` settings and writes to `assets/<tape>.svg`.
- A tape with `Use landing` applies `doc` first, then overrides `fontSize` to `13`. `landing`
  declares `output`, which replaces the `outDir` inherited from `doc`, so the tape writes to
  `assets/<tape>.png`.
- A tape with `Exec showcase chart` runs `dotnet run --no-build showcase chart`.

## See also

- [How to share settings with presets](xref:docs.how-to.presets) — task-oriented guide.
- [Configuration options reference](xref:docs.reference.configuration-options) — every setting name and value.
- [Tape file syntax reference](xref:docs.reference.tape-syntax) — `Use`, `Run`, and `Exec`.
- [CLI commands reference](xref:docs.reference.cli-commands) — `vcr migrate` factors tapes into a `vcr.toml`.

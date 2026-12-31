---
title: "Duration and Value Parsing Reference"
description: "How VCR# parses durations in each place they appear — tape commands, Set values, vcr.toml, and the command line — and what a number without a unit means in each."
uid: "docs.reference.duration-parsing"
order: 4350
---

VCR# accepts time values in several places, and they do not all parse the same way. This page is
the reference for duration units and for what a number **without** a unit means in each position.

String quoting, number literals, and the rest of the lexical rules are in the
[tape syntax reference](xref:docs.reference.tape-syntax). The catalog of settings is the
[configuration options reference](xref:docs.reference.configuration-options).

## Duration literals

A duration literal is a number immediately followed by a unit suffix, with **no space** between
them. The number may be an integer or a decimal with a leading digit (`0.5s`, not `.5s`). Units are
lowercase.

| Suffix | Unit | Example |
| --- | --- | --- |
| `ms` | milliseconds | `250ms` |
| `s` | seconds | `2s`, `1.5s` |
| `m` | minutes | `1m`, `0.5m` — **not accepted in a tape `Set` value** (see below) |

```tape
Set InactivityTimeout 250ms
Set WaitTimeout 1.5s
Set MaxWaitForInactivity 120s
Sleep 750ms
Sleep 2m
```

> [!IMPORTANT]
> The minutes suffix is a **parse error in a tape `Set` value**: `Set WaitTimeout 2m` fails with
> ``unexpected identifier `m` ``. Write the value in seconds (`Set WaitTimeout 120s`). `m` works in
> tape command arguments (`Sleep 2m`, `Wait@10m`) and in unquoted `vcr.toml` values
> (`waitTimeout = 2m`).

## Summary by position

| Position | With a unit | Bare integer | Bare decimal |
| --- | --- | --- | --- |
| Tape command argument: `Sleep`, `Type@`, key `@`, `Wait@` | `ms`, `s`, `m` | **seconds** | seconds (`0.5` = 500ms) |
| Tape `Set` of a duration setting | `ms`, `s` only — `m` is a parse error | **days** | error |
| Tape `Set TypingSpeed` | `ms`, `s` only — `m` is a parse error | **milliseconds** | error |
| `vcr.toml` preset key (unquoted) | `ms`, `s`, `m` | same as tape `Set` | error |
| `--set KEY=VALUE` on the command line | **error** — use `hh:mm:ss` | days (`TypingSpeed`: milliseconds) | error |
| `vcr snap` / `vcr capture` `--end-buffer` | `ms`, `s` only | milliseconds | milliseconds |

Writing an explicit `ms` or `s` unit is unambiguous everywhere except `--set`.

## Tape command arguments

`Sleep`, the `@speed` suffix on `Type` and special keys, and the `@timeout` suffix on `Wait` read a
number with no unit as **seconds**.

```tape
Sleep 0.5        # 500 milliseconds
Sleep 750ms      # explicit unit
Wait@2 /ready/   # time out after 2 seconds
Type@0.5 "slow"  # 500 ms between characters for this Type only
```

- A decimal needs a leading digit. `Type@.5 "slow"` is a parse error; write `Type@0.5`.
- A zero value on `Type@`, a key `@`, or `Wait@` is treated as "not given" and the default applies.

**Prefer an explicit unit on `Sleep`.** Line breaks are not significant, and a bare number may be
followed by a separate unit word, so a bare-number `Sleep` followed by a special-key line reads the
key name as the unit and fails. `Sleep 1s` followed by `Enter` is fine.

```text
Sleep 1
Enter        # error: Invalid duration unit: Enter
```

On a special key, `@speed` is the gap **between repeats** (`Down@100ms 3`); it has no effect on a
single press.

## `Set` duration values

In a tape, a duration literal with an `ms` or `s` unit works for every duration setting. The `m`
unit does not: `Set WaitTimeout 2m` is a parse error, so write `120s`.

A value **without** a unit is passed to .NET's `TimeSpan.Parse`:

- A bare integer is a number of **days**. `Set WaitTimeout 5` is five days, not five seconds.
- A bare decimal (`Set WaitTimeout 1.5`) is a format error at record time.

```tape
Set WaitTimeout 5s     # 5 seconds
```

`TypingSpeed` is the one exception: a bare integer there is **milliseconds**, so
`Set TypingSpeed 60` and `Set TypingSpeed 60ms` are the same.

The duration-typed settings are `TypingSpeed`, `WaitTimeout`, `InactivityTimeout`,
`MaxWaitForInactivity`, `ScreenshotInactivityTimeout`, `StartWaitTimeout`, `StartBuffer`,
`EndBuffer`, `HoldDuration`, and `StartupDelay`. The last five are accepted but currently have no
effect; defaults and meanings are in the
[configuration options reference](xref:docs.reference.configuration-options).

`vcr validate` does not apply setting values, so neither the days trap nor a bare-decimal error is
reported by it.

## `vcr.toml` preset values

An unquoted value shaped like a duration literal (`endBuffer = 5s`, `waitTimeout = 250ms`) is parsed
as a duration. Anything else follows the tape `Set` rules: a bare integer is days (milliseconds for
`typingSpeed`). A **quoted** duration (`waitTimeout = "5s"`) is a plain string and fails with a
format error when a tape that uses the preset is recorded.

## `--set` on the command line

`--set` passes its value through as raw text, so unit suffixes are not understood:

```bash
vcr demo.tape --set WaitTimeout=00:00:05   # 5 seconds
vcr demo.tape --set TypingSpeed=40         # 40 ms
```

- `--set WaitTimeout=5s` fails: `String '5s' was not recognized as a valid TimeSpan.`
- `--set WaitTimeout=5` is five days.
- `TypingSpeed` accepts a bare integer as milliseconds; `--set TypingSpeed=40ms` fails.

## `--end-buffer` on `snap` and `capture`

`--end-buffer` has its own parser: a number followed by `ms` or `s`, or a bare number meaning
milliseconds. `m` is not accepted. The option is accepted but currently has no effect.

## See also

- [Configuration options reference](xref:docs.reference.configuration-options) — every `Set` setting, its type, and its default.
- [Tape file syntax reference](xref:docs.reference.tape-syntax) — the full command grammar and lexical rules.
- [How to sleep](xref:docs.how-to.sleeping) — when to use `Sleep` versus `Wait`.

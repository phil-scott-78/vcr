---
title: "Duration and Value Parsing Reference"
description: "How VCR# parses durations in each place they appear — tape commands, Set values, vcr.toml, and the command line — and what a number without a unit means in each."
uid: "docs.reference.duration-parsing"
order: 4350
---

This page is the reference for duration units and for what a number **without** a unit means in
each place a duration can be written.

String quoting, number literals, and the rest of the lexical rules are in the
[tape syntax reference](xref:docs.reference.tape-syntax). The catalog of settings is the
[configuration options reference](xref:docs.reference.configuration-options).

## Duration literals

A duration literal is a number immediately followed by a unit suffix, with **no space** between
them. The number may be an integer or a decimal, including a leading-dot decimal (`.5s`). The unit
must end the word.

| Suffix | Unit | Example |
| --- | --- | --- |
| `ms` | milliseconds | `250ms` |
| `s` | seconds | `2s`, `1.5s`, `.5s` |
| `m` | minutes | `1m`, `0.5m` |

```tape
Set InactivityTimeout 250ms
Set WaitTimeout 1.5s
Set MaxWaitForInactivity 2m
Sleep 750ms
```

## Summary by position

| Position | With a unit | Number without a unit |
| --- | --- | --- |
| Tape command argument: `Sleep`, `Type@`, key `@`, `Wait@` | `ms`, `s`, `m` | **seconds** |
| `Set` of a duration setting — in a tape, a `vcr.toml` preset, or `--set` | `ms`, `s`, `m` | **seconds** |
| `Set TypingSpeed` — in a tape, a `vcr.toml` preset, or `--set` | `ms`, `s`, `m` | **milliseconds** |
| `vcr snap` / `vcr capture` `--end-buffer` | `ms`, `s`, `m` | **seconds** |

Decimals are allowed everywhere (`0.5`, `.5`).

## Tape command arguments

`Sleep`, the `@speed` suffix on `Type` and special keys, and the `@timeout` suffix on `Wait` read a
number with no unit as **seconds**.

```tape
Sleep 1          # 1 second
Sleep .5         # 500 milliseconds
Sleep 750ms      # explicit unit
Sleep 2 s        # the unit may be a separate word
Wait@2 /ready/   # time out after 2 seconds
Type@.5 "slow"   # 500 ms between characters for this Type only
```

- After a bare number, a separate `ms`, `s`, or `m` word (any case) is read as its unit. Any other
  word starts the next command.
- A zero value on `Type@`, a key `@`, or `Wait@` is treated as "not given" and the default applies.
- On a special key, `@speed` is the gap **between repeats** (`Down@100ms 3`); it has no effect on a
  single press.

## Duration settings

The duration-typed settings are `TypingSpeed`, `WaitTimeout`, `InactivityTimeout`,
`MaxWaitForInactivity`, `ScreenshotInactivityTimeout`, `StartWaitTimeout`, `StartBuffer`,
`EndBuffer`, `HoldDuration`, and `StartupDelay`. `StartWaitTimeout`, `StartBuffer`, and
`StartupDelay` are deprecated and have no effect, but their values are still parsed by these rules.
Defaults and meanings are in the
[configuration options reference](xref:docs.reference.configuration-options).

A duration setting accepts the same value forms wherever it is set:

| Value form | Example | Meaning |
| --- | --- | --- |
| Duration literal | `5s`, `500ms`, `2m` | As written. |
| Bare number | `5`, `0.5` | **Seconds.** For `TypingSpeed` only, **milliseconds**. |
| Quoted number with a unit | `"5s"`, `"500ms"`, `"2m"` | As written. |
| `hh:mm:ss` string | `"00:00:05"` | A .NET `TimeSpan`. Must be quoted in a tape. |

```tape
Set WaitTimeout 5              # 5 seconds, the same as 5s
Set TypingSpeed 60             # 60 milliseconds, the same as 60ms
Set InactivityTimeout "2s"     # quoted, with a unit
Set MaxWaitForInactivity "00:01:00"
```

### In `vcr.toml`

Preset values follow the same table: `waitTimeout = 5s`, `waitTimeout = 5`, `waitTimeout = "5s"`,
and `waitTimeout = 00:00:05` are all five seconds.

### With `--set`

`--set` values are read as tape `Set` values:

```bash
vcr demo.tape --set WaitTimeout=5s --set TypingSpeed=40
vcr demo.tape --set WaitTimeout=00:00:05
```

### Range checks

`WaitTimeout` must be greater than zero; `TypingSpeed`, `InactivityTimeout`,
`MaxWaitForInactivity`, and `EndBuffer` must not be negative. A value that cannot be read as a duration fails with
`Invalid value '<value>' for setting '<name>'`. Both are reported by `vcr validate` and by
`vcr <tape>` before the shell launches.

## `--end-buffer` on `snap` and `capture`

`--end-buffer` sets `EndBuffer` and accepts the same value forms as the setting:
`--end-buffer 500ms`, `--end-buffer 2s`, `--end-buffer 0.05m`, and `--end-buffer 3` (three
seconds).

## See also

- [Configuration options reference](xref:docs.reference.configuration-options) — every `Set` setting, its type, and its default.
- [Tape file syntax reference](xref:docs.reference.tape-syntax) — the full command grammar and lexical rules.
- [How to sleep](xref:docs.how-to.sleeping) — when to use `Sleep` versus `Wait`.

---
title: "Migrate Legacy Tapes"
description: "Mine the copy-pasted Set lines out of a directory of tapes into a vcr.toml preset and rewrite each tape to Use it."
uid: docs.how-to.migrate
order: 2850
---

When you have a folder of tapes that all open with the same block of `Set` lines, `vcr migrate` extracts that shared "house style" into a [`vcr.toml`](xref:docs.reference.vcr-toml) preset and rewrites each tape to [`Use`](xref:docs.how-to.presets) it. Every rewrite is equivalence-checked against the original, and a tape whose rewrite would differ is left untouched.

Tapes that still use commands or settings removed from the grammar cannot be migrated until they parse. If you are coming from VHS, see [Coming from VHS](#coming-from-vhs) for what to replace first.

## Preview the migration (dry run)

`vcr migrate` is a **dry run by default** — it prints the `vcr.toml` it would generate and a per-tape table, but writes nothing. Run it against the directory holding your tapes:

```powershell
vcr migrate samples/
```

You get three things in the output:

- The generated `vcr.toml`, showing the mined preset(s).
- A table of every tape: how many duplicated `Set` lines would be removed, and whether the rewrite is safe (`Use <preset>`), skipped (with a reason), or `unchanged`.
- A before/after diff for the first couple of rewritten tapes, plus a summary line.

Nothing is touched on disk until you pass `--write`.

## Apply the migration

When the dry run looks right, re-run with `--write`:

```powershell
vcr migrate samples/ --write
```

This writes `vcr.toml` into the target directory and rewrites every tape that passed the equivalence gate. A tape is rewritten to drop the `Set` lines that matched the mined house style and to gain a single `Use <preset>` line near the top. When the tape opens with `Output`, the `Use` line goes after it:

```tape
Output cast.svg

Use doc
Type "echo hello"
Enter
Wait
```

The `Set Theme`, `Set FontSize`, and friends that used to sit at the top are now inherited from the preset.

## How tapes are clustered

`vcr migrate` does not assume your whole directory shares one style. It greedily peels off **profiles**: it mines the majority house style of the remaining tapes, claims every tape that fits it cleanly, then repeats on the rest.

- The largest profile is named by `--preset` (default `doc`).
- Additional profiles are named after the leading filename token shared by their tapes (for example, tapes named `landing-*.tape` cluster into a `landing` preset).
- When more than one profile is found, the settings common to **all** of them are lifted into a shared `[preset.base]`, and each profile preset is emitted with `inherits = "base"`.

A tape that fits no profile is left untouched and reported with a skip reason such as `no shared profile` or `nothing to extract`.

## Tune the threshold

A setting only moves into a preset when a strong majority of the cluster's tapes share the same value. That majority is controlled by `--threshold` (a fraction, default `0.6`):

```powershell
# Only extract settings that ~90% of tapes agree on
vcr migrate samples/ --threshold 0.9

# Be more aggressive: extract anything a bare majority shares
vcr migrate samples/ --threshold 0.5
```

Raise the threshold for a conservative migration that only factors out near-universal settings; lower it to pull more into the preset.

## Recurse into subdirectories

By default `vcr migrate` only looks at `.tape` files directly inside the directory. Add `-r`/`--recursive` to include nested folders. The single generated `vcr.toml` is written at the directory you pointed at, and is discovered by every tape beneath it (config is resolved by walking up from each tape's directory):

```powershell
vcr migrate docs/ --recursive --write
```

## The equivalence guarantee

Each candidate rewrite is checked against the original: VCR# resolves both the original commands and the rewritten `Use`-based version and compares a fingerprint of the two. If they differ, the rewrite is discarded and the tape is left exactly as it was, reported as `equivalence drift (left untouched)`. The summary line tells you whether anything drifted: it either confirms that every rewrite resolves to an identical config and action sequence, or warns how many tapes were left untouched.

The fingerprint covers the action sequence (every `Type`, key, `Wait`, `Sleep`, `Exec`, and so on), the `Output` paths, `Env` values, and these settings: `Cols`, `Rows`, `FontSize`, `FontFamily`, `LetterSpacing`, `LineHeight`, `Theme`, `TransparentBackground`, `DisableCursor`, `CursorBlink`, `Padding`, `EndBuffer`, `StartBuffer`, `TypingSpeed`, `Shell`, `WorkingDirectory`, `Framerate`, and `Mode`/`Size` (static and fit).

> [!IMPORTANT]
> The check does **not** compare `PlaybackSpeed`, `Loop`, `LoopCount`, `MaxColors`, `WaitTimeout`, `InactivityTimeout`, `SvgIntrinsicSize`, `SvgMetadata`, or the `fit-height` variant of `Size`. If one of those is mined into the preset, a tape in the same profile that never set it will start inheriting it, and the check will not flag that. Review the dry-run `vcr.toml` for those keys before you pass `--write`.

> [!TIP]
> If the summary reports tapes left untouched due to equivalence drift, that is migrate protecting you, not a bug. Those tapes used a value that does not survive the round-trip cleanly; leave them as literal `Set` lines, or fix them by hand.

## Deprecated settings in the preset

When one of the two deprecated boolean settings is mined into a preset, `vcr migrate` writes it to the generated `vcr.toml` under its modern name:

- `Set StaticOutput true` becomes `mode = static` (see [`Mode`](xref:docs.how-to.static-widgets)).
- `Set FitToContent true` becomes `size = fit` (see [`Size`](xref:docs.reference.configuration-options)).

This only applies to settings that move into the preset. A `Set StaticOutput` or `Set FitToContent` line that is not shared widely enough to be mined stays in its tape as written; it still works, with a deprecation warning, until you change it to `Set Mode static` or `Set Size fit` by hand.

## Coming from VHS

VCR# is inspired by [VHS](https://github.com/charmbracelet/vhs), and most of the tape grammar will feel familiar — but several VHS commands and settings were removed and are now **parse errors**. There is no automatic converter for these; rewrite them by hand.

### Removed commands (parse errors)

| VHS command | Use instead |
|---|---|
| `Copy` / `Paste` | `Type "..."` the literal text, or drive a real clipboard with [`Exec`](xref:docs.tutorials.exec-commands). |
| `Require` | Nothing — VCR# checks only for FFmpeg, and only when an `Output` is `.gif`/`.mp4`/`.webm`. |
| `Source` | A [`vcr.toml` preset](xref:docs.reference.vcr-toml) pulled in with [`Use`](xref:docs.how-to.presets). |

### Removed settings (parse errors)

| Removed setting | Use instead |
|---|---|
| `Set Width` / `Set Height` | `Set Cols` and `Set Rows` (the grid is sized in cells, not pixels). |
| `Set WaitPattern` | The pattern goes on the command: `Wait /regex/`. See [Waiting for output](xref:docs.how-to.waiting). |
| `Set CssVariables` | Nothing — there is no CSS injection. Pick a built-in [theme](xref:docs.how-to.themes); there is no per-color override. |

> [!IMPORTANT]
> `vcr migrate` does **not** rewrite these removed commands or settings — a tape that still contains them will fail to parse, so migrate reports it as `could not parse` and skips it. Run [`vcr validate`](xref:docs.reference.cli-commands) on a single tape to see the exact parse error, fix it, then migrate.

## See also

- [Share settings with vcr.toml presets](xref:docs.how-to.presets)
- [vcr.toml reference](xref:docs.reference.vcr-toml)
- [Tape syntax reference](xref:docs.reference.tape-syntax)
- [CLI commands reference](xref:docs.reference.cli-commands)

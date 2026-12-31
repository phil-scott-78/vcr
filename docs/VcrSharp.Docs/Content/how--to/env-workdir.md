---
title: "Set Environment Variables and Working Directory"
description: "Set environment variables with Env and launch the session in a specific directory with Set WorkingDirectory."
uid: "docs.how-to.env-workdir"
order: 2660
---

## Overview

Two tape lines let you control the environment the recorded shell starts in:

- The `Env KEY "value"` command defines an environment variable the launched process can read.
- The `Set WorkingDirectory "path"` setting launches the session in a specific directory.

Both take effect **before** the session starts, so they shape the shell and any [`Exec`](xref:docs.reference.tape-syntax) command from the very first frame.

## Set an environment variable

Use `Env` with a key and a **quoted** value:

```tape
Env KEY "value"
```

The variable is exported into the shell's environment before launch, so anything the session runs — a typed command or an `Exec` process — can read it.

```tape
Output "env-vars.svg"

Set Cols 80
Set Rows 8

Env DEMO_GREETING "hello from Env"
Type "echo $env:DEMO_GREETING"
Enter
Wait
```

The recording types a command that echoes the variable back, so the value you set is visible on screen:

<VcrTape src="../demos/env-vars.svg" />

> [!NOTE]
> The value must be a quoted string. `Env DEMO_GREETING hello` (no quotes) is a parse error. Use `Env DEMO_GREETING "hello"`.

> [!TIP]
> Reference the variable using your shell's own syntax. On Windows PowerShell (the default shell) that is `$env:DEMO_GREETING`; in bash or zsh it is `$DEMO_GREETING`. `Env` only sets the variable — how you read it back is up to the command you `Type` or `Exec`.

You can set several variables by repeating `Env`:

```tape
Env API_URL "https://api.example.com"
Env API_TOKEN "demo-token-123"
Env NODE_ENV "production"
```

Because `Env` is applied before launch, it works whether your tape drives a bare REPL (no `Exec`) or runs a hidden `Exec` process. See [Exec vs Type](xref:docs.tutorials.exec-commands) for the difference.

## Set the working directory

`Set WorkingDirectory` launches the shell in the directory you name, so relative paths and `Get-Location`/`pwd` resolve against it:

```tape
Output "working-directory.svg"

Set Cols 80
Set Rows 8
Set WorkingDirectory ".."

Type "Get-Location"
Enter
Wait
```

The session starts one directory up from where `vcr` was run (this demo is rendered from the tape's own folder), and the typed command confirms it:

<VcrTape src="../demos/working-directory.svg" />

The path can be absolute or relative. A relative path is resolved against the process working directory at record time (typically where you run `vcr`), so prefer an absolute path when the recording must be reproducible from anywhere.

> [!IMPORTANT]
> The directory must exist, and nothing checks it ahead of time. [`vcr validate`](xref:docs.reference.cli-commands) only parses the tape, so it reports a tape with a missing `WorkingDirectory` as valid. The recording then fails when the shell is launched, with a generic launch error (on Windows, `CreateProcess (ConPTY child) failed`) that does not name the path. If you see that error, check `WorkingDirectory` first.

## Combining both

Set the directory and the environment together to fully describe the session's context:

```tape
Output "build.svg"

Set WorkingDirectory "C:/projects/myapp"
Env BUILD_CONFIG "Release"

Exec "dotnet build -c $env:BUILD_CONFIG"
Wait /Build succeeded/
```

Here the build runs in the project directory and reads the configuration from the environment, and nothing about the setup is echoed on screen because the command runs via `Exec`. (`$env:BUILD_CONFIG` is PowerShell syntax; under bash write `$BUILD_CONFIG`.)

## See also

- [Tape syntax reference](xref:docs.reference.tape-syntax) — full grammar for `Env` and every `Set` setting.
- [CLI commands](xref:docs.reference.cli-commands) — what `vcr validate` does and does not check.
- [Run real commands with Exec](xref:docs.tutorials.exec-commands) — how the launch shape changes when a tape uses `Exec`.
- [Configuration options](xref:docs.reference.configuration-options) — the complete list of `Set` settings and their defaults.

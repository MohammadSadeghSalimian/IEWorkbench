# IEWorkbench User Guide

## Purpose

IEWorkbench is a thin WPF GUI for running:

- `inspector`
- `CodeEditor.Cli`
- `dotnet`

It helps coordinate the Inspector to AI to CodeEditor workflow, but it does not replace those tools and it does not perform AI reasoning itself.

## Recommended Workflow

1. Set the repo root.
2. Set the solution path.
3. Select the Inspector executable.
4. Select the CodeEditor executable.
5. Optionally verify both tools with the version buttons.
6. Run Inspector and capture the output.
7. Paste the Inspector output to the AI.
8. Paste the compact CodeEditor plan from the AI into the CodeEditor stdin box.
9. Run `CodeEditor ai-preview`.
10. Review the result.
11. Run `CodeEditor apply-preview`.
12. Run `dotnet build` or `CodeEditor.Cli test`.

## Workbench Tab

Use the top form to set:

- repo root
- solution path
- Inspector executable path
- CodeEditor executable path
- dotnet executable path
- build target

Use the `Browse...` buttons instead of pasting long paths manually when possible.

The Inspector panel lets you:

- enter Inspector arguments
- paste clipboard text into the arguments box
- enter optional stdin
- copy stdin
- run Inspector

The CodeEditor panel lets you:

- enter CodeEditor arguments
- paste clipboard text into the arguments box
- paste a compact plan into stdin
- copy stdin
- run `ai-preview`
- run `test`
- run `apply-preview`
- run `dotnet build`

The latest result panel shows:

- latest command line
- exit code
- start time
- duration
- stdout
- stderr
- combined result

Use the copy buttons to move stdin, stdout, stderr, or the full result back to the clipboard. This is especially useful when a command fails and you need to paste the exact diagnostics into a new AI chat.

## Command History Tab

This tab keeps a recent history of executed commands and their results.

Use it when you need to:

- recheck exactly what arguments were used
- copy a prior command
- recover stdin that was used
- inspect stdout or stderr from an earlier run

## Preview Cache Tab

This tab exposes CodeEditor preview cache entries.

Important behavior:

- `ai-preview` creates the cache file.
- `apply-preview` applies the cached expanded plan.
- `apply-preview` does not need Inspector again.
- if source changed after preview, cached hashes still protect apply from stale edits

Use the tab to:

- list preview cache entries
- select a request id
- apply a cached preview
- clear a selected preview
- clear all previews

## Persistent Settings

Settings are stored at:

`%LocalAppData%\IEWorkbench\settings.json`

They are loaded on startup, saved on shutdown, and also auto-saved while the user edits important path and argument fields.

To reset settings:

1. Close IEWorkbench.
2. Delete `%LocalAppData%\IEWorkbench\settings.json`.

If the settings file is corrupted, IEWorkbench falls back to defaults and keeps a `.bad` backup.

## Version Verification

Recommended CLI checks:

```powershell
inspector version --format json
CodeEditor.Cli version --output json
CodeEditor.Cli test --root "<repo>" --target "<solution>" --output json --clipboard
```

Use the reported executable path to confirm the expected binary is running.

## Common Problems

### Wrong executable path

Select the explicit published binary instead of relying on `PATH`.

### Old CodeEditor on PATH

If `ai-preview`, `ai-apply`, `apply-preview`, or `preview-cache` seem unavailable, you are probably launching an old `CodeEditor.Cli.exe`.

### Wrong solution path

Inspector commands depend on the selected solution path being correct.

### Missing preview request id

`apply-preview` needs a request id produced by a previous `ai-preview`.

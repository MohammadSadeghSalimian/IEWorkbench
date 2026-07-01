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
9. Run `CodeEditor ai-preview`. The Markdown report (the default display) shows status, changed files, and a `Safe to apply: yes/no` line.
10. Review the result. `Run apply-preview quick` becomes enabled once a request id is detected from the preview — or you can paste/type a request id directly into the Request Id box yourself.
11. Run `apply-preview` (the "Run apply-preview quick" button uses the detected/entered request id automatically).
12. Click `Run tests` in the Build / Test group — it runs CodeEditor's `test` command against the Build Command/Target (or the solution path if that's empty) and shows a Markdown test report. You don't need to type the test command by hand.
13. Once tests pass, use the Git group to `git status`, then `Commit` (requires a non-empty commit message) or `Commit + Push` in one click.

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
- run `ai-preview` (the Run button is disabled while the arguments contain `--stdin` and the plan box is empty, so it can't hang waiting for input that never arrives)
- run `apply-preview` quickly using the detected or manually entered Request Id
- run `dotnet build`
- run tests (`Run tests` in the Build / Test group; runs CodeEditor's `test` command against Build Command/Target, falling back to the solution path)

Buttons are grouped by purpose (Preview/Apply, Build/Test, Clipboard/Reports, Cleanup, Git) rather than listed in one undifferentiated row.

The Git group lets you:

- `Git status` — runs `git status --short --branch` and shows a Markdown report (branch, changed files).
- Enter a commit message — `Commit` and `Commit + Push` are disabled until this is non-empty.
- `Commit` — runs `git add .` then `git commit -m "<message>"`. Refuses to commit if there are no changes or the message is empty; reports the commit hash on success.
- `Push` — runs `git push`.
- `Commit + Push` — runs status, add, commit, then push, in that order, and stops before pushing if the commit step fails.

The latest result panel shows:

- latest command line
- exit code
- start time
- duration
- stdout
- stderr
- combined result
- **Safe to apply** and **Files written** — parsed directly out of a CodeEditor `--output markdown` report (see below), shown as `yes`/`no`/`n/a`

Use the copy buttons to move stdin, stdout, stderr, or the full result back to the clipboard. This is especially useful when a command fails and you need to paste the exact diagnostics into a new AI chat.

### Reading Markdown results without JSON

CodeEditor's `--output markdown` is the default template for `ai-preview`/`apply-preview`/`test`. IEWorkbench understands enough of that Markdown to drive the UI without needing JSON:

- the `**Status:**` line determines overall success/failure for the status badge
- the `Request id: ...` line is used the same way a JSON `requestId` field would be, including enabling `Run apply-preview quick`
- the `- Safe to apply: yes/no` line populates the Safe to apply indicator
- the `Files written: YES/NO` line populates the Files written indicator
- the `## Changed files` and `## Failed operations` sections are parsed when present (visible in the full report text; not yet broken out into separate widgets)

You do not need to switch to `--output json` for the normal preview → apply → test → commit workflow.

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
CodeEditor.Cli test --root "<repo>" --target "<solution>" --output markdown --clipboard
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

`apply-preview` needs a request id, either auto-detected from a previous `ai-preview` result or typed/pasted directly into the Request Id box. `Run apply-preview quick` stays disabled until one of those is present.

### Preview seems to hang

This should no longer happen: the Run button for CodeEditor is disabled whenever the arguments contain `--stdin` and the plan box is empty, and CodeEditor itself now fails fast with "No plan provided" if it is ever invoked with `--stdin` and nothing on standard input. If a run still appears stuck, it is a genuinely long-running build/test, not an empty-input hang.

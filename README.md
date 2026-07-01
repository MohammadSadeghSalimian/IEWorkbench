# IEWorkbench

IEWorkbench is a thin WPF orchestrator for `inspector`, `CodeEditor.Cli`, and `dotnet`.

It is meant to reduce PowerShell churn while keeping Inspector and CodeEditor as the real tools.

## What It Is

- A GUI shell for running Inspector, CodeEditor, and build commands.
- A place to keep the active repo root, solution path, executable paths, latest result, command history, and preview cache in one window.
- A helper for the Inspector to AI to CodeEditor workflow.

## What It Is Not

- Not an AI engine.
- Not a replacement for Inspector.
- Not a replacement for CodeEditor.
- Not a code editor.
- Not a place to reimplement Inspector or CodeEditor business logic.

## Main Workflow

1. Set `Repo Root`.
2. Set `Solution Path`.
3. Set `Inspector Executable Path`.
4. Set `CodeEditor Executable Path`.
5. Optionally verify both tools with the version buttons.
6. Run an Inspector command such as `ai-batch --format json --codeeditor-only true --ai true --clipboard true`.
7. Paste the Inspector output to the AI.
8. Paste the compact CodeEditor plan returned by the AI into the CodeEditor stdin box.
9. Run `CodeEditor ai-preview`.
10. Review the latest result (Markdown report by default — status, changed files, `Safe to apply: yes/no`).
11. Run `apply-preview` quickly using the detected or manually entered request id.
12. Click `Run tests` to run CodeEditor's `test` command without retyping it.
13. Use the Git group to check status, commit, push, or commit + push in one click.

## Tabs

### Workbench

This is the main execution tab.

- Configure repo, solution, executable paths, and build target.
- Use `Browse...` to select the repo folder, solution file, executables, and build target.
- Use templates for Inspector `ai-batch`, `ai-report`, `search`, and CodeEditor `ai-preview`, `test`, `apply-preview`, cache actions, and `version`.
- Paste clipboard text directly into Inspector or CodeEditor command arguments as well as stdin boxes.
- Run Inspector, CodeEditor preview/apply-preview, `Run tests`, and `dotnet build` — buttons are grouped by purpose (Preview/Apply, Build/Test, Clipboard/Reports, Cleanup, Git).
- The CodeEditor Run button is disabled whenever the arguments require `--stdin` and the plan box is empty, so it never launches a process that would hang waiting for input.
- `Run apply-preview quick` enables once a request id is detected from a successful preview, or once one is typed/pasted into the Request Id box manually.
- Review stdout, stderr, combined result, latest command line, exit code, duration, and (parsed from a CodeEditor Markdown report) Safe to apply / Files written.
- Copy stdin, stdout, stderr, or the full combined result.
- Git group: `Git status`, `Commit` (disabled until a commit message is entered), `Push`, and one-click `Commit + Push`. Commit refuses to run with no changes or an empty message; Commit + Push stops before pushing if the commit step fails.

### Command History

This records the recent commands IEWorkbench ran.

- Review command line, stdin, stdout, stderr, exit code, duration, and request id.
- Copy the command line or any captured stream.

### Preview Cache

This surfaces CodeEditor preview cache entries from `.codeeditor/previews`.

- `ai-preview` creates the cached expanded plan.
- `apply-preview` applies that cached expanded plan by request id.
- Stale file or target changes are still protected by the hashes inside the cached plan.
- You can list, apply, clear one preview, or clear all previews from the UI.

## Persistent Settings

IEWorkbench saves user settings to:

`%LocalAppData%\IEWorkbench\settings.json`

The following values persist between launches:

- `Repo Root`
- `Solution Path`
- `Inspector Executable Path`
- `CodeEditor Executable Path`
- `dotnet Executable Path`
- `Build Command/Target`
- `Inspector Command Arguments`
- `CodeEditor Command Arguments`

Settings are loaded on startup, saved on shutdown, and auto-saved while important fields are edited with a small debounce.

If the settings file does not exist, IEWorkbench uses safe defaults:

- repo root: empty
- solution path: empty
- inspector executable: known publish path if found, otherwise `inspector`
- CodeEditor executable: known publish path if found, otherwise `CodeEditor.Cli`
- dotnet executable: `dotnet`
- build target: empty until a solution is selected

If the settings file is corrupt, IEWorkbench falls back to defaults and keeps a backup as `settings.json.bad`.

## Verifying CLI Versions

Recommended commands:

```powershell
inspector version --format json
CodeEditor.Cli version --output json
CodeEditor.Cli test --root "<repo>" --target "<solution>" --output markdown --clipboard
```

Inside IEWorkbench, the version buttons also show the resolved executable path returned by each CLI. Use that to confirm PowerShell is not running an older binary from `PATH`.

## Common Problems

### Wrong executable path

If a version check fails or a command exits immediately, verify the selected executable path points to the intended published binary.

### Old CodeEditor on PATH

If `ai-preview`, `ai-apply`, `apply-preview`, or `preview-cache` appear to be missing, PowerShell is probably finding an older `CodeEditor.Cli.exe`. Check `CodeEditor.Cli version` and `CodeEditor.Cli --help`, or use the explicit published executable path in IEWorkbench.

### Wrong solution path

If Inspector cannot open the solution, verify `Solution Path` is pointing at the intended `.sln` or `.slnx` file.

### Missing preview request id

`apply-preview` requires the request id produced by `ai-preview`. IEWorkbench will usually pick it up from the last preview result, but if needed you can select it from Preview Cache or paste the request id into the relevant field/arguments.

### Failed command needs to be shared

Use the latest result copy buttons or the command history copy buttons. IEWorkbench preserves stdin, stdout, stderr, exit code, and full result text for failed commands so you can paste the exact diagnostics into ChatGPT/Codex.

## Additional Guide

- [docs/user-guide.md](C:/Users/Sadegh/source/repos/IEWorkbench/docs/user-guide.md)

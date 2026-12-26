# To-Do Desktop App

A lightweight, standalone Windows desktop to-do app built with C# and WPF, compiled into a single double-clickable executable (`TodoApp.exe`) with zero external dependencies, no browser, no local server, and no `localStorage`.

## Features

- Add, inline-edit (`Double-click` or pencil icon), complete, delete, and **Clear done**
- **All / Active / Done** filters with live task counts
- Saves automatically on every change to `Documents\TodoApp\todos.json` (atomic UTF-8 JSON without BOM)
- Tracks local ISO-8601 timestamps with timezone offset:
  - `createdAt` — when the task was created
  - `updatedAt` — when the task was last modified
  - `completedAt` — when the task was checked off (`null` while active)
- Hover over any task to see its created and completed date/time
- Click the **`todos.json`** pill in the top-right corner to reveal your data file in File Explorer
- Automatic `.bak` backup if `todos.json` is ever corrupted

## Run

Double-click [`TodoApp.exe`](TodoApp.exe) anywhere on Windows (no installer required).

Optional CLI flag to use a different data folder:

```powershell
.\TodoApp.exe --data-dir "C:\path\to\folder"
```

## Rebuild from Source

Uses the built-in .NET Framework 4.x C# compiler (`csc.exe`) on Windows:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\build.ps1
```

Make sure `TodoApp.exe` is closed before rebuilding so it can be overwritten in place.

## Data Format

`Documents\TodoApp\todos.json`:

```json
[
  {
    "id": "cac79b2c534a4383907440fa55a68b90",
    "title": "Submit expense report",
    "completed": true,
    "createdAt": "2026-12-26T13:08:32+05:30",
    "updatedAt": "2026-12-26T13:08:33+05:30",
    "completedAt": "2026-12-26T13:08:33+05:30"
  }
]
```

## Project Layout

- `TodoApp.exe` — compiled standalone Windows executable
- `build.ps1` — icon generator + `csc.exe` build script
- `src/` — C# source files (`Program.cs`, `MainWindow.cs`, `TodoStore.cs`, `TodoItem.cs`, `JsonCodec.cs`), app manifest, and icon generator
- `backup/todos.json` — optional snapshot backup of tasks (the live app always reads/writes `Documents\TodoApp\todos.json`)

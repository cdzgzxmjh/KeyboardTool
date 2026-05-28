# AGENTS.md

This file provides guidance to AI coding agents when working with code in this repository.

## Project overview

A .NET 8 WinForms keyboard macro tool — single EXE, double-click to run on Windows x64. Maps source keys/mouse buttons to target keys that fire continuously at configurable intervals. All types in the `KeyboardTool` namespace, one file per class in the project root.

## Build commands

```bash
dotnet build -c Release
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -o release
```

## Key architectural decisions

- **Hooks installed in `OnLoad`**, not the constructor. `SynchronizationContext.Current` is null in the constructor; use `Control.BeginInvoke` for UI-thread marshaling.
- **`GlobalKeyHook.ActiveCaptureBox`** is a static property. Key capture works by the hook checking this before normal dispatch — capture mode always takes priority.
- **`KeyLoopEngine`** has three public methods: `StartLoop` (for idle→start), `SwitchLoop` (for running→different mapping, fires `LoopChanged` only once), `StopLoop`. The caller in `MainForm.OnGlobalKeyDown` decides which to call and plays the corresponding sound directly.
- **`KeyCaptureBox` must inherit from `TextBox`**, not `UserControl`. A `UserControl` wrapper causes inconsistent row heights in `TableLayoutPanel` cells.
- **Mappings table uses explicit column widths** (`AutoSize = false`, all `Absolute` styles). Never use `Percent` columns — they caused first-row-layout-is-different bugs.
- **`HookKeyEventArgs`** has the `Hook` prefix to avoid collision with `System.Windows.Forms.KeyEventArgs`.

## Key code patterns

### Key identifier format
- Keyboard: `Keys` enum `.ToString()` — `"A"`, `"F8"`, `"LControlKey"`
- Mouse: `"MouseMiddle"`, `"MouseXButton1"`, `"MouseXButton2"`
- `KeyCaptureBox.GetDisplayName` converts to human-readable Chinese labels

### Column width calculation (`RefreshTableLayout`)
```
available = scrollPanel.ClientSize.Width
fixed = 42 (index) + 34 (arrow) + 145 (interval) + 60 (remove) = 281
variable = max(0, available - 281)
sourceCol = variable / 2
targetCol = variable - sourceCol
totalHeight = HEADER_HEIGHT + mappingCount * ROW_HEIGHT
```

### Single-instance mechanism
- Global `Mutex` named `Global\KeyboardMacroTool_SingleInstance` in `Program.Main`
- `FindWindow(null, "键盘宏工具")` to locate the hidden window
- `PostMessage(WM_RESTORE_APP)` to tell the existing instance to `RestoreFromTray()`
- `MainForm.WndProc` handles `WM_RESTORE_APP` registered via `RegisterWindowMessage`

### Config
- `config.json` alongside the EXE, `System.Text.Json` via `ConfigManager`
- `AppConfig` has `ToggleKey` (default `"F8"`) and `List<KeyMapping>` (each with `SourceKey`, `TargetKey`, `IntervalMs`)

### Sound
- `SoundService` generates PCM WAV in memory (8kHz, 16-bit, mono)
- Played via `SoundPlayer.PlaySync()` on `Task.Run` background threads
- `SemaphoreSlim` serializes playback so rapid events don't overlap

### Close behavior
- Clicking X: `TaskDialogPage` with three buttons — "隐藏到后台" / "退出程序" / "取消"
- Tray right-click → "退出" skips the dialog
- `_reallyClosing` flag prevents the dialog from showing during programmatic exit

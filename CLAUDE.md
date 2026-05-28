# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Publish

```bash
dotnet build -c Release                          # dev build
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -p:EnableCompressionInSingleFile=true -o release  # single exe
```

Output: `release/KeyboardTool.exe` — self-contained, no runtime dependencies, double-click to run on Windows x64.

## Architecture

This is a .NET 8 WinForms keyboard macro tool. All types live in the `KeyboardTool` namespace, one file per class in the project root.

**Key flow:**
1. `Program.cs` — single-instance gate via global `Mutex`. If another instance exists, posts `WM_RESTORE_APP` to the existing window and exits.
2. `MainForm` — builds the entire UI in code (no designer). Three-row `TableLayoutPanel`: settings bar (FlowLayoutPanel), mappings table (6-column grid with explicit column widths recalculated on resize), bottom button bar.
3. `GlobalKeyHook` — installs `WH_KEYBOARD_LL` + `WH_MOUSE_LL` low-level hooks in `OnLoad` (after UI thread message pump is ready). Uses `Control.BeginInvoke` to marshal events to the UI thread (NOT `SynchronizationContext` — it's null in the constructor). Returns `1` from the hook proc to suppress keys.
4. `KeyLoopEngine` — `System.Windows.Forms.Timer`-based loop that fires `KeySender.SendKey` at the configured interval. Has `StartLoop` (stop old + start new, fires null then mapping), `SwitchLoop` (silent stop + start, fires mapping only), `StopLoop`.
5. `KeyCaptureBox` — extends `TextBox` (was briefly `UserControl`; `TextBox` ensures consistent sizing in TableLayoutPanel cells). Clicking sets `GlobalKeyHook.ActiveCaptureBox` static; the hook feeds the next key press to it.
6. `SoundService` — generates PCM WAV sine tones in memory, plays via `SoundPlayer` on background threads with a `SemaphoreSlim` to serialize playback.

**Key code conventions:**
- Keyboard keys are stored as `Keys` enum `.ToString()` (e.g. `"A"`, `"F8"`, `"LControlKey"`)
- Mouse buttons use special strings: `"MouseMiddle"`, `"MouseXButton1"`, `"MouseXButton2"`
- Config is `config.json` in the EXE directory, read/written by `ConfigManager` using `System.Text.Json`
- The mappings table uses `AutoSize = false` with explicit calculated column widths — never `Percent` columns (they caused first-row layout bugs)
- Column width calculation: fixed columns (index 42 + arrow 34 + interval 145 + remove 60 = 281px) subtracted from available width, remainder split equally between source and target columns
- The `HookKeyEventArgs` class is named with a `Hook` prefix to avoid collision with `System.Windows.Forms.KeyEventArgs`

**Close behavior:** clicking X shows a `TaskDialogPage` with three buttons (hide to tray / exit / cancel). Right-click tray → "退出" bypasses the dialog and exits directly.

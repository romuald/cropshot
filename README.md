# CropShot

A lightweight Windows tray application for taking cropped screenshots.
Press **Ctrl+Alt+C**, drag a rectangle over any part of your screen, and the
region is saved as a PNG file in your chosen folder — no dialogs, no
interrupting your workflow.

## Features

- **Global hotkey** — `Ctrl+Alt+C` works from any application
- **Drag-to-select overlay** — the screen dims, you drag a rectangle, and the
  shot is saved the moment you release the mouse button
- **Multi-monitor and DPI aware** — captures the whole virtual screen, with
  crisp physical-pixel output on scaled displays (PerMonitorV2)
- **Saves to a folder you choose** — defaults to `Pictures\CropShot`, files are
  named `CropShot_20250101_143025.png`
- **System tray app** — runs in the background; tray menu offers
  *Capture now*, *Settings…* (save folder picker) and *Exit*
- **Single instance** — launching it twice does nothing the second time
- No external dependencies beyond the .NET runtime

## Requirements

- Windows 10 or 11
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) (to build), or
  just the .NET 8 Desktop Runtime (to run a published build)

## Build and run

```powershell
dotnet build -c Release
dotnet run -c Release
```

## Publish a single .exe

Framework-dependent (small, needs .NET Desktop Runtime installed):

```powershell
dotnet publish -c Release -r win-x64 --self-contained false /p:PublishSingleFile=true
```

Self-contained (larger, runs on any Windows 10/11 machine with no runtime
installed):

```powershell
dotnet publish -c Release -r win-x64 --self-contained true /p:PublishSingleFile=true
```

The executable appears in `bin\Release\net8.0-windows\win-x64\publish\`.

## Usage

1. Start `CropShot.exe` — a tray icon appears (no main window).
2. Press **Ctrl+Alt+C** (or use the tray menu → *Capture now*).
3. The screen dims; drag a rectangle and release to save, or press **Esc** to
   cancel.
4. A balloon notification shows the full path of the saved file.

### Changing the save folder

Tray icon → *Settings…* → *Browse…* → *Save*. The setting is stored in
`%APPDATA%\CropShot\settings.json`.

### Changing the hotkey

The hotkey is registered in `App.xaml.cs` (`RegisterGlobalHotkey`). Change
`ModControl | ModAlt` and/or `VkC` there — modifiers come from the
`MOD_*` constants in the Win32 `RegisterHotKey` documentation.

## Project layout

| File | Purpose |
| --- | --- |
| `App.xaml(.cs)` | Tray icon, single-instance mutex, global hotkey registration |
| `OverlayWindow.xaml(.cs)` | Full-screen dim overlay, rubber-band selection, pixel-accurate region mapping |
| `SettingsWindow.xaml(.cs)` | Save-folder picker |
| `Services/ScreenService.cs` | Virtual-screen bounds, GDI capture, crop and save |
| `Services/SettingsService.cs` | JSON settings in `%APPDATA%\CropShot` |

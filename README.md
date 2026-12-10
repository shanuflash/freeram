# FreeRam
**You can download free ram? (maybe)**

A lightweight tool that helps lower RAM usage when you need it the most. Rewritten from scratch in C# / WPF. Automatically frees up RAM by trimming background processes. Your active window (such as the game you're playing or the video editor) is always left alone.

Built for systems with less than 16GB RAM where memory gets eaten up by apps running in the background.

## Installation
Download `FreeRam.exe` from the [latest release](https://github.com/shanuflash/freeram/releases/latest) and run it.

> Requires [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

## Using it
FreeRam lives in the system tray. Run it once and forget about it.

- **Click the tray icon** for a small panel: current RAM use, a **Free up RAM** button, and an **Auto-clean** switch.
- **Right-click the tray icon** for: Free up RAM now, Auto-clean, Start with Windows, Advanced…, Exit.
- Hover the icon to see current RAM use.

By default it cleans automatically when RAM hits 85%, then waits until usage drops below 70% (and at least 5 minutes) before cleaning again. Most people never need to change this. If you do, **Advanced…** has three presets (Gentle, Balanced, Aggressive) and custom values.

## How it works
- Performs soft memory trim on background processes (SSD friendly)
- Skips your active window, system processes, and small apps
- Checks RAM every 2 seconds and shows how much memory each clean freed
- Settings are saved to `%AppData%\FreeRam\settings.json`
- "Start with Windows" uses a Task Scheduler entry, so there's no admin prompt at login

## Notes
- Requires admin privileges
- Windows x64 only

## Screenshots
<img width="430" height="712" alt="image" src="https://github.com/user-attachments/assets/d3115072-fc4b-4423-9af7-3b84b5932e5c" />

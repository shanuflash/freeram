# FreeRam
**You can download free ram? (maybe)**

A tiny tray app that lowers RAM usage when you need it most. It frees memory by trimming background processes and always leaves your active window alone (the game you're playing, the video you're editing).

Most useful on PCs with 8 GB of RAM or less, where background apps fill memory fast.

<img src="docs/panel.png" width="284" alt="FreeRam tray panel showing 26% memory in use, a Free up RAM button and the Auto-clean switch" />

## Installation
1. Download `FreeRam.exe` from the [latest release](https://github.com/shanuflash/freeram/releases/latest).
2. Run it. There's no window: FreeRam goes straight to the system tray (near the clock, or under the `^` arrow).

> Requires [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/10.0)

## Using it
Run it once and forget about it. It cleans automatically in the background.

- **Click the tray icon** for a small panel in the corner: RAM use, a **Free up RAM** button, an **Auto-clean** switch, and how much the last clean freed.
- **Right-click the tray icon** for: Open FreeRam, Free up RAM now, Auto-clean, Start with Windows, Advanced…, Exit.
- **Hover the icon** to see current RAM use.

### Settings
The defaults suit most PCs: clean when RAM reaches 85%, then wait until it drops below 70% (and at least 5 minutes) before cleaning again.

To change them, click the gear in the panel (or **Advanced…** in the menu):

| Preset | Cleans at | Good for |
|---|---|---|
| Gentle | 90% | Only when memory is nearly full |
| Balanced (default) | 85% | Most PCs |
| Aggressive | 75% | 8 GB PCs |

Custom values are under **Custom values** if you want exact numbers. Settings are saved to `%AppData%\FreeRam\settings.json`.

### Start with Windows
Tick **Start with Windows** in the right-click menu. FreeRam adds a Task Scheduler entry, so it starts at sign-in without an admin prompt, and it works on battery too.

If you move `FreeRam.exe`, tick it again from the new location. To turn it off, untick it.

## How it works
- Soft-trims the memory of background processes (SSD friendly, no forced paging)
- Skips your active window, critical system processes, and small apps (under 50 MB)
- Checks RAM every 2 seconds

## Notes
- Requires admin privileges (Windows will ask when you start it manually)
- Windows x64 only

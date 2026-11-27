# Rayburst Speed Float

[简体中文](README.md) | **English**

![platform](https://img.shields.io/badge/platform-Windows-blue)
![framework](https://img.shields.io/badge/.NET%20Framework-4.0%2B-512BD4)
![license](https://img.shields.io/badge/license-MIT-green)

An always-on-top speed chart widget for [Rayburst](https://github.com/AnInsomniacy/rayburst), the successor of Motrix Next.

Watching the main window while downloading is oddly compulsive: the number ticks up and it feels like the speed is climbing, so you keep staring at it. This widget plots speed as a history curve and adds a trend verdict, so a glance is enough.

![widget](assets/widget.png)

![settings panel](assets/settings.png)

## Features

- **Rolling line chart**: one sample per second, time window switchable between 1 / 5 / 10 / 30 minutes
- **Idle throttling**: when there are no tasks and the speed is 0, polling drops from 1 s to 4 s (measured CPU: ~0.4% → ~0.16% of one core). Gaps are backfilled with zero samples so the time axis and the "last N min" label stay accurate
- **Trend arrow**: mean of the last 5 s compared with the previous 10 s; ±8% or more shows ▲ / ▼, otherwise →
- **Average reference line**: window average drawn as a dotted line, with average / peak / actual span in the footer
- **Auto-scaling Y axis**: peak rounded up to a 1 / 2 / 5 / 10 step with 18% headroom; the ceiling decays slowly on the way down so the curve does not jump on every wobble
- **Follows Rayburst's palette**: reads `colorScheme` (rayburst / amber / space / mint / rose / coral / glacier / evergreen / graphite / sakura), `customColorScheme` and `theme`, applying changes within about a second without a restart. `theme: auto` follows the Windows app light/dark setting
- **UI language follows Rayburst**: reads its `locale` (`auto` resolves to the system language). Simplified Chinese / Traditional Chinese / English are supported; anything else falls back to English. Applied within about a second, no restart
- **Topmost, frameless**: drag anywhere to move; position and preferences are remembered
- **Single instance**: launching it again does not open a second widget — the running one is brought to front and flashes its border
- **Custom-drawn settings panel** (right-click): time window, opacity 70–100%, upload-speed toggle, start with Windows, quit
- **No false "offline" flicker**: data is fetched on a background thread and the offline state only appears after 3 consecutive failures, so a single timeout never flashes an error. Offline shows "—" on top, keeps the last curve, and distinguishes "not running" (cannot connect) from "not responding" (timeout)
- **Status text**: when Rayburst is closed the footer says so and the last curve stays

## Requirements

- Windows 10 1803+ / Windows 11 (which ship with .NET Framework 4.8); older systems need .NET Framework 4.0 or newer
- Rayburst 4.x installed and running

## Quick start

1. Download `RayburstSpeedFloat.exe`
2. Double-click it — the widget appears in the bottom-right corner of the screen
3. If it says "Rayburst 未运行" (Rayburst is not running), just start Rayburst; no configuration needed

The first run creates `settings.ini` in `%APPDATA%\RayburstSpeedFloat\`.

## Usage

- **Left-drag**: move the widget
- **Right-click**: open the settings panel; click elsewhere or press Esc to close
- **Quit**: the last row of the settings panel

No registry writes, no services. The only system change is the `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` entry written if you enable "start with Windows" in the panel. Uninstall = delete the exe and `%APPDATA%\RayburstSpeedFloat\`.

## How it works

Rayburst embeds [aria2-next](https://github.com/AnInsomniacy/aria2-next) as its download engine and exposes aria2's JSON-RPC interface on `127.0.0.1:29100` by default. This widget:

1. Reads `rpcListenPort` and `rpcSecret` from `%APPDATA%\dev.aninsomniacy.rayburst\config.json`
2. Polls `aria2.getGlobalStat` for `downloadSpeed` / `uploadSpeed` / `numActive` — once per second while downloads are active, every 4 s when idle
3. Keeps the samples in memory and draws them as a line

Each poll also checks the modification time of `config.json`; if it changed, `colorScheme` / `customColorScheme` / `theme` and `locale` are re-read, and the palette and UI strings recomputed — so switching theme or language in Rayburst updates the widget within a second or two.

Port and secret are read at runtime, so changing them in Rayburst needs no changes here.

**Privacy**: only `127.0.0.1` is contacted. No network access, no log files, no telemetry. Speed samples live in memory only and are gone when the widget closes.

## Build from source

Use the compiler that ships with .NET Framework, no SDK required:

```powershell
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" `
  /target:winexe /optimize+ /win32icon:RayburstSpeedFloat.ico /out:RayburstSpeedFloat.exe `
  /r:System.dll /r:System.Drawing.dll /r:System.Windows.Forms.dll SpeedFloat.cs
```

The output is a single ~80 KB exe (icon included) with no third-party DLL dependencies.

To change the look: the palette follows Rayburst (accent + light/dark) and the surface colors are derived from the accent by `Palette.From(accent, dark)`; skip the config read in `ApplyPalette` to hard-code one. Size and font sizes are constants at the top of `FloatWindow` (`W` / `H` / `PadX` / `Radius` and the `Font` fields); the trend threshold lives in `Trend()`.

## Repo layout

```
SpeedFloat.cs            Single-file source (widget + custom-drawn settings panel)
RayburstSpeedFloat.ico   App icon, 16-256 px
assets/icon.png          Icon preview; assets/make_icon.py renders it
RayburstSpeedFloat.exe   Prebuilt binary attached to the latest release
assets/widget.png        Screenshot of the widget
assets/settings.png      Screenshot of the settings panel
```

## Known limitations

- Shows the **global** aggregate speed only; there is no per-task curve (that would need polling `aria2.tellActive`)
- Fixed 300×122 window, no resizing
- History is kept in memory only — restarting clears it, nothing is written to disk
- Only the **accent color and light/dark mode** are followed. Surface colors are derived from the accent, not taken from Material 3's full HCT tonal palette, so the shading will not match Rayburst's main window pixel for pixel
- Rayburst-specific: depends on its `config.json` fields and its locally enabled RPC
- UI language covers Simplified Chinese / Traditional Chinese / English only; other Rayburst locales fall back to English
- The screenshots show the Chinese interface
- The exe is not code-signed, so the first run may trigger a SmartScreen prompt ("More info" → "Run anyway")

## Credits

- [Rayburst](https://github.com/AnInsomniacy/rayburst) — the download manager itself; this widget reuses its theme colors
- [aria2-next](https://github.com/AnInsomniacy/aria2-next) — provides the RPC interface the data comes from

## License

MIT

Copyright (c) 2026 Rechalliberalexmoll

<div align="center">

<img src="docs/images/logo.png" width="96" alt="PadNav icon" />

# PadNav

**Control your whole Windows PC from the couch with an Xbox controller.**

A TV-style launcher, a virtual mouse and keyboard, automatic game detection, media and volume keys,
and a full-screen system telemetry dashboard — all on the controller.

[![CI](https://github.com/aaditya420/PadNav/actions/workflows/ci.yml/badge.svg)](https://github.com/aaditya420/PadNav/actions/workflows/ci.yml)
[![CodeQL](https://github.com/aaditya420/PadNav/actions/workflows/codeql.yml/badge.svg)](https://github.com/aaditya420/PadNav/actions/workflows/codeql.yml)
[![Release](https://img.shields.io/github/v/release/aaditya420/PadNav?include_prereleases&sort=semver)](https://github.com/aaditya420/PadNav/releases)
[![License: MIT](https://img.shields.io/badge/license-MIT-green.svg)](LICENSE)
![Windows 10/11 x64](https://img.shields.io/badge/Windows-10%20%7C%2011%20x64-0078D4)
![.NET 11](https://img.shields.io/badge/.NET-11-512BD4)

<img src="docs/images/menu.png" alt="PadNav menu" width="900" />

</div>

## Contents

- [Features](#features)
- [Install](#install)
- [First-time setup](#first-time-setup)
- [Controls](#controls)
- [System stats](#system-stats)
- [Configuration](#configuration)
- [Command line](#command-line)
- [Troubleshooting](#troubleshooting)
- [Privacy](#privacy)
- [Building from source](#building-from-source)
- [Roadmap](#roadmap)
- [Contributing](#contributing) · [License](#license)

## Features

- **Console-style menu** on the Xbox button: big tiles for YouTube (the TV interface, fully D-pad driven),
  Netflix, Prime Video, JioHotstar, Steam Big Picture, Epic, Xbox, and Windows shortcuts. Add your own tiles.
- **Mouse mode** everywhere else: left stick moves the pointer (hold LT for precision), right stick scrolls,
  A/X click, B goes back, Y opens the on-screen keyboard, LB/RB switch windows.
- **TV-remote mode** for remote-friendly apps such as YouTube TV: D-pad and A/B behave like a TV remote.
- **Game mode, automatically**: games from Steam, Epic, EA, Ubisoft, Rockstar, GOG and Xbox libraries — and any
  other full-screen app — get the controller untouched. Hold **View + Menu** to override for the current app.
- **Volume and media** on **View + D-pad** in every mode, including in games.
- **Power menu**: close the current app, sleep, screen off, lock, restart, shut down, sign out.
- **Full-screen system telemetry**: CPU, GPU (including PCIe link width and speed), memory, every drive, network,
  Wi-Fi, fans, temperatures and top processes — plus an “All sensors” page with every reading and its min–max.
- **Starts with Windows** (optional) with admin rights and no UAC prompt, so the virtual mouse also works in
  admin windows such as Task Manager and installers.

## Install

**Requirements:** Windows 10 (version 2004) or Windows 11, x64, and an XInput controller (any Xbox controller —
Bluetooth, USB or Xbox Wireless Adapter).

1. Download the latest release from the [Releases page](https://github.com/aaditya420/PadNav/releases):
   - **`PadNav-<version>-setup.exe`** — installer with Start menu shortcut, optional “start when I sign in”, and uninstaller.
   - **`PadNav-<version>-win-x64-portable.zip`** — no install; unzip anywhere and run `PadNav.exe`.
2. Run it. A tray icon appears and the toast says *“PadNav is running — press the Xbox button for the menu”*.

Both downloads include the .NET runtime, so nothing else needs to be installed. Each release lists SHA-256
checksums, and the files carry [build provenance](https://docs.github.com/actions/security-for-github-actions/using-artifact-attestations)
you can check with `gh attestation verify <file> --repo aaditya420/PadNav`.

> **SmartScreen:** releases aren't code-signed yet, so Windows may warn about an unrecognised app the first time.
> Choose *More info → Run anyway* if you downloaded it from this repository.

## First-time setup

These are one-off tweaks that stop other software from fighting PadNav for the controller:

| What | Where | Why |
|---|---|---|
| **Start with Windows (as admin)** | The installer option, or tray icon → *Start with Windows (as admin)* | Starts PadNav at sign-in with admin rights (no UAC prompt), so the mouse also works in admin windows. |
| **Xbox Game Bar** | Settings → Gaming → Xbox Game Bar → turn off *“Open Xbox Game Bar using this button on a controller”* | Otherwise the Xbox button opens Game Bar as well as PadNav. |
| **Steam** | Steam → Settings → Controller → turn off *Guide Button Focuses Steam* and the desktop layout / Steam Input for Xbox controllers | Otherwise Steam also reacts to the Xbox button and may move the pointer twice. |
| **Windows controller-to-keyboard mapping** | See [Controller stops responding after opening Settings](#controller-stops-responding-after-opening-settings-or-the-store) | Windows can grab the controller for Store apps and not give it back. |
| **CPU temperature & motherboard fans** *(optional)* | Install the free [PawnIO](https://pawnio.eu/) driver (`winget install namazso.PawnIO`) and run PadNav as admin | These sensors need a kernel driver; everything else works without it. |

## Controls

**Anywhere**

| Input | Action |
|---|---|
| **Xbox button** | Open / close the menu |
| **View + Menu** (tap together) | Open / close the menu (fallback if the Xbox button is taken) |
| **View + Menu** (hold 1 s) | Lock *game mode* or *mouse mode* for the current app |
| **Hold View + D-pad ↑ / ↓** | Volume up / down (keeps going while held) |
| **Hold View + D-pad ← / →** | Previous / next track |
| **Hold View + X / A** | Mute / play-pause |

**Mouse mode** (desktop and normal apps)

| Input | Action |
|---|---|
| Left stick | Move the pointer — hold **LT** for slow, precise movement |
| Right stick | Scroll (vertical and horizontal) |
| **A** / **X** / **L3** | Left / right / middle click (hold A to drag) |
| **B** | Back (browser back in browsers and Explorer, Esc elsewhere) |
| **Y** | On-screen keyboard |
| D-pad | Arrow keys |
| **LB** / **RB** | Switch windows (Alt+Tab): keep tapping, **A** picks, **B** cancels |
| **RT** | Play / pause |
| **View** / **Menu** | Task View / Enter |
| **R3** | Start menu |

**TV-remote mode** (YouTube TV): D-pad or left stick = arrows, **A** = Enter, **B** = Back, **X** = Backspace,
**Y** = keyboard, right stick moves the pointer and **R3** clicks.

**Game mode**: the controller is left completely alone; only the Xbox button and the View combos are watched.

**In the menu**: D-pad / left stick move, **A** select, **B** back, **LB/RB** switch tab, **View** opens system stats,
right stick scrolls. The keyboard works too (arrows, Enter, Esc, Tab).

## System stats

Open it from the **System Stats** tile, with **View** in the menu, or from the tray icon.

<img src="docs/images/stats.png" alt="System stats overview" width="900" />

**LB/RB** switches to *All sensors* — every sensor LibreHardwareMonitor can read, grouped by device, with the
minimum and maximum since PadNav started:

<img src="docs/images/stats-sensors.png" alt="All sensors page" width="900" />

<sub>Screenshots use sample data. Regenerate them with `PadNav.exe --render-screenshots docs/images`.</sub>

What's shown, and what it needs:

| Area | Details | Needs |
|---|---|---|
| CPU | Load (total + per core), clock, temperature, package power, core voltage | Temperature/power/voltage: admin + PawnIO |
| GPU | Load, VRAM, core/hotspot/memory temperature, fan RPM and %, clocks, power, video engine, **PCIe link now vs. max** | — (NVIDIA via the driver, AMD/Intel via LibreHardwareMonitor) |
| Memory | In use, available, committed | — |
| Storage | Per drive: type and bus, temperature, health, data written, read/write speed, activity, every volume's space | Temperature/health/I/O: admin |
| Network | Per adapter: down/up speed, totals, link speed; Wi-Fi network, signal, link rate, band, channel | — |
| Fans & temperatures | Every fan with RPM and duty, CPU/GPU/board/drive/RAM temperatures | Board fans and temperatures: admin + PawnIO |
| Processes | Top processes by CPU with memory use | — |

> **PCIe:** GPUs narrow their link at idle to save power, so *x2 Gen1* on an idle desktop is normal.
> If the label turns into **PCIe (low!)** while the GPU is busy, the card is running on fewer lanes than the slot
> supports — reseat it, clean the contacts, check riser cables and the BIOS slot settings.

## Configuration

Settings live in `%LOCALAPPDATA%\PadNav\config.json` (tray → *Edit tiles & settings*). Restart PadNav after
editing. If the file has a mistake, PadNav keeps your file untouched, uses defaults and writes the error to the log.

| Setting | Default | Meaning |
|---|---|---|
| `cursorSpeed` | `1700` | Pointer speed in pixels per second at full stick |
| `cursorCurve` | `2.2` | Response curve; higher = finer control near the centre |
| `precisionFactor` | `0.3` | Speed multiplier while LT is held |
| `stickDeadzone` | `0.18` | Stick deadzone (0–1) |
| `scrollSpeed` | `16` | Wheel notches per second at full right stick |
| `invertScroll` | `false` | Flip scroll direction |
| `rumble` | `true` | Short vibrations on menu open and mode changes |
| `hideIdentifiers` | `false` | Hide the PC name and Wi-Fi network name on the stats screen |
| `remoteStatsEnabled` | `false` | Serve the stats as read-only JSON (`/api/summary`) for a phone or watch. No authentication: only use on a network you trust |
| `remoteStatsPort` | `8789` | TCP port for the stats API |
| `remoteStatsAddress` | `""` | IPv4 address to listen on; empty = this PC's [Tailscale](https://tailscale.com/) address, found automatically |
| `autoGameMode` | `true` | Hand the controller to games automatically |
| `gameProcesses` | `[]` | Process names (no `.exe`) always treated as games |
| `nonGameProcesses` | browsers, players, … | Process names never treated as games |
| `extraGameFolders` | `[]` | More folders whose programs are games |
| `tiles` | see below | Home tab tiles, grouped by `section` |

**Tiles** — each entry looks like this:

```jsonc
{
  "id": "plex",
  "section": "Watch",            // row heading; "Watch" and "Play" get large tiles, others compact ones
  "title": "Plex",
  "subtitle": null,
  "color": "#E5A00D",
  "glyph": "E714",               // Segoe Fluent Icons code point
  "type": "chromeApp",           // uri | appsFolder | exe | chromeApp | internal
  "target": "https://app.plex.tv",
  "args": null,
  "chromeProfile": null,         // chromeApp: separate Chrome profile (needed for a custom user agent)
  "userAgent": null,             // chromeApp: e.g. a TV user agent
  "fullscreen": false,
  "remoteControl": false         // chromeApp + chromeProfile: use TV-remote controls in this window
}
```

| `type` | `target` example |
|---|---|
| `uri` | `steam://open/bigpicture`, `ms-settings:`, `https://…` |
| `appsFolder` | A Store app's AppUserModelID, e.g. `4DF9E0F8.Netflix_mcm4njqhnhss8!Netflix.App` (find yours with PowerShell `Get-StartApps`) |
| `exe` | `%ProgramFiles%\VideoLAN\VLC\vlc.exe` (environment variables are expanded; extra arguments go in `args`) |
| `chromeApp` | A URL opened as a Chrome app window |
| `internal` | `stats`, `taskview`, `desktop`, `keyboard` |

## Command line

```text
PadNav.exe                         start (or open the menu if PadNav is already running)
PadNav.exe --menu | --stats        open the menu / stats screen in the running copy
PadNav.exe --exit                  stop the running copy
PadNav.exe --install-autostart     register the start-with-Windows task (asks for admin)
PadNav.exe --uninstall-autostart   remove it
PadNav.exe --render-screenshots <folder>   render README screenshots with sample data
```

## Troubleshooting

#### Controller stops responding after opening Settings or the Store

Windows 11 turns controllers into keyboard keys for Store-style apps (Settings, Store, Xbox app) and, while it does,
background apps like PadNav only receive the Xbox button. Sometimes it never lets go until a restart. Turning the feature
off fixes it — run this in an **admin** terminal, then restart the PC once:

```powershell
reg add "HKLM\SOFTWARE\Microsoft\Input\Settings\ControllerProcessor\ControllerToVKMapping" /v Enabled /t REG_DWORD /d 0 /f
```

(Undo with `/d 1`.) Store apps then no longer react to the controller by themselves; PadNav's mouse mode drives them instead.

#### No sound in Netflix / everything

Check **Settings → System → Sound → Output**. Virtual audio drivers (Voicemeeter, Voicemod, …) sometimes make themselves the
default device; if that app isn't running, all sound goes nowhere.

#### The pointer doesn't work in Task Manager or installers

Windows blocks input from normal apps into admin windows. Turn on *Start with Windows (as admin)* (tray icon), or use
tray → *Restart as admin*. UAC prompts on the secure desktop can't be controlled by any app; a self-signed UIAccess build
can control them if you move UAC off the secure desktop — see [docs/uiaccess.md](docs/uiaccess.md) (advanced).

#### The Xbox button does nothing

Make sure Game Bar and Steam aren't using it (see [first-time setup](#first-time-setup)). Use **View + Menu** as a fallback.
Over Bluetooth Windows only reports the Xbox button as a brief press, which is why PadNav never uses it as a held modifier.

#### CPU temperature says “needs driver”

Install [PawnIO](https://pawnio.eu/) and run PadNav as admin. Drive health and temperatures need admin only.

#### Anything else

Tray → *Open log* (`%LOCALAPPDATA%\PadNav\padnav.log`). For controller problems, create an empty file named
`debug-input` in `%LOCALAPPDATA%\PadNav`; every controller state change and the app in front are then logged. Delete it
when you're done. Please include relevant log lines when you [open an issue](https://github.com/aaditya420/PadNav/issues/new/choose).

## Privacy

PadNav makes **no network requests** and collects **no telemetry**. Settings and logs stay in `%LOCALAPPDATA%\PadNav`.
The only things that go online are the apps and web pages you launch from it. The optional stats API
(`remoteStatsEnabled`, off by default) only answers requests on your own network; it never sends anything out.

## Building from source

You need Windows 10/11 and the [.NET 11 SDK](https://dotnet.microsoft.com/download).

```powershell
git clone https://github.com/aaditya420/PadNav.git
cd PadNav
dotnet build PadNav.slnx -c Release
dotnet test --solution PadNav.slnx -c Release
dotnet run --project src/PadNav -c Release
```

Release artifacts (installer needs [Inno Setup 6](https://jrsoftware.org/isinfo.php)):

```powershell
./build/package.ps1 -Version 0.1.0                 # zip + installer + checksums in ./artifacts
./build/package.ps1 -Version 0.1.0 -SkipInstaller  # zip only
```

How the code is organised: [docs/ARCHITECTURE.md](docs/ARCHITECTURE.md).

## Roadmap

- Controller-native on-screen keyboard and app/game search (with Steam library artwork)
- Audio tab: per-app volume and one-press output switching (TV ↔ headphones)
- Wi-Fi and Bluetooth tab: connect networks and headphones from the couch
- Settings screen inside the menu (no more editing JSON)

Ideas and votes welcome in [issues](https://github.com/aaditya420/PadNav/issues).

## Contributing

Contributions are very welcome — see [CONTRIBUTING.md](CONTRIBUTING.md) for the setup, coding guidelines and how pull
requests are reviewed. Please follow the [Code of Conduct](CODE_OF_CONDUCT.md), and report security issues privately as
described in [SECURITY.md](SECURITY.md).

## License

[MIT](LICENSE). Hardware monitoring is powered by [LibreHardwareMonitor](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor)
(MPL-2.0); see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).

PadNav is not affiliated with or endorsed by Microsoft or Xbox. Xbox is a trademark of the Microsoft group of companies.

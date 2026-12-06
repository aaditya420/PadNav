# Architecture

PadNav is two projects: **`PadNav.Core`** (all logic, no UI) and **`PadNav`** (a thin WPF app). Everything in the core
that touches the outside world goes through a small interface, so the logic can be unit-tested with fakes.

## Input: from the controller to the screen

```mermaid
flowchart LR
    X[XInput] -->|~120 Hz| CS[ControllerService]
    CS -->|PadState + dt| R[InputRouter]
    FG[ForegroundMonitor<br/>+ GameDetector] -->|IForegroundSource| R
    R --> CT[ComboTracker]
    CT -->|InputFrame| M{active mode}
    M --> D[DesktopModeHandler]
    M --> T[RemoteModeHandler]
    M --> O[OverlayModeHandler]
    M --> G[Game: nothing]
    D & T -->|IInputSink| S[Win32InputSink<br/>SendInput]
    O & D & T -->|IOverlay| H[OverlayHost<br/>menu · stats · toast]
```

- **`ControllerService`** polls up to four XInput slots on a background thread, merges them into one `PadState`
  (buttons, normalised sticks, triggers as virtual buttons) and calls the router with the elapsed time.
- **`InputRouter`** picks the `ControlMode` each tick:
  overlay open → `Overlay`; user lock or a game in front → `Game`; a remote-control tile's window → `Remote`; else `Desktop`.
  It handles the Xbox button, then hands the tick to the mode's `IControlModeHandler`. Switching modes calls `Reset()`
  on the old handler so nothing stays held (mouse buttons, Alt).
- **`ComboTracker`** recognises combos that work in every mode (View + Menu, View + media keys), turns lone View/Menu
  presses into "taps", and hides combo buttons from the handlers until they're released.
- Building blocks shared by the handlers: `MouseEmulator` (stick → pointer/wheel), `PointerButtons` (pad → mouse buttons
  with guaranteed release), `WindowSwitcher` (Alt+Tab), `DirectionRepeater` (keyboard-style auto-repeat).
- **`ForegroundMonitor`** polls the foreground window, finds the executable and classifies it with **`GameDetector`**
  (game library folders from `GameLibraries`, user lists, full-screen check).
- The app's **`OverlayHost`** implements `IOverlay`. Calls from the controller thread are marshalled to the UI thread.

## System stats

```mermaid
flowchart LR
    LHM[LibreHardwareMonitor] --> SS[StatsService]
    WIN[Windows APIs<br/>WMI · netsh · perf counters · NVML] --> SS
    SS -->|1 Hz while visible| C1[CpuCollector] & C2[GpuCollector] & C3[MemoryCollector] & C4[StorageCollector] & C5[NetworkCollector] & C6[ThermalCollector] & C7[ProcessCollector] & C8[SensorCatalogCollector]
    C1 & C2 & C3 & C4 & C5 & C6 & C7 & C8 --> SN[StatsSnapshot]
    SN --> SW[StatsWindow]
```

`StatsService` only samples while the stats screen is visible. Each `IStatsCollector` fills one part of a
`StatsSnapshot` with display-ready values (strings and numbers), so the window just binds to them. Helpers:
`SensorQuery` (sensor lookup), `DiskMap` (disk ↔ drive letters), `PcieMonitor` (NVML or Windows device properties),
`WifiInfo` (`netsh` parsing), `UnitFormat` and `History` (sparklines).

## Process model

- **Single instance** per session (`SingleInstance`, a named mutex). A second `PadNav.exe --menu | --stats | --exit`
  signals the running copy through `CommandChannel` (named events with a low-integrity label, so a normal process can
  signal an elevated PadNav), then exits.
- **Autostart** is a Task Scheduler logon task with *highest privileges* (`Autostart`), registered from an XML
  definition: no time limit, runs on battery, normal priority. The installer registers it with `--install-autostart`.
- **Configuration** is JSON in `%LOCALAPPDATA%\PadNav` (`ConfigStore`): created with defaults if missing, never
  overwritten if broken.

## Adding things

- **A new tile type:** extend `TileType`, handle it in `AppLauncher.Launch`, add a test, document it in the README.
- **A new stats area:** add a collector implementing `IStatsCollector`, register it in `StatsService`, add fields to
  `StatsSnapshot`, and bind them in `StatsWindow.xaml`.
- **A new controller behaviour:** put it in the relevant mode handler (or a new building block) and cover it with a
  `PadDriver` test in `InputRouterTests`.

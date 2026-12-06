# Changelog

All notable changes to PadNav are documented here. The format follows
[Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and the project uses
[Semantic Versioning](https://semver.org/).

## [Unreleased]

## [0.1.0] - 2026-12-06

First public release.

### Added

- Full-screen, controller-driven menu (Xbox button) with launcher tiles for YouTube (TV interface),
  Netflix, Prime Video, JioHotstar, Steam Big Picture, Epic Games, Xbox and Windows shortcuts.
- Power tab: close app, sleep, screen off, lock, restart, shut down, sign out (risky actions need a second press).
- Mouse mode: left stick pointer with precision trigger, right-stick scrolling, clicks, back, arrow keys,
  Alt+Tab on the bumpers, Task View, Start menu and the on-screen keyboard.
- TV-remote mode for remote-control apps (YouTube TV): D-pad/stick arrows, A = Enter, B = Back.
- Automatic game detection (Steam, Epic, EA, Ubisoft, Rockstar, GOG and Xbox libraries, plus any full-screen app)
  that hands the controller to the game; hold View + Menu to lock game or mouse mode.
- Volume and media keys on View + D-pad / X / A, in every mode.
- Full-screen system telemetry: CPU, GPU (including PCIe link width/generation), memory, drives, network,
  Wi-Fi, fans, temperatures, top processes, and an "All sensors" page.
- Optional logon task that starts PadNav with admin rights, single-instance handling, and a command line
  (`--menu`, `--stats`, `--exit`, `--install-autostart`, `--uninstall-autostart`, `--render-screenshots`).
- Installer, portable zip and SHA-256 checksums.

[Unreleased]: https://github.com/aaditya420/PadNav/compare/v0.1.0...HEAD
[0.1.0]: https://github.com/aaditya420/PadNav/releases/tag/v0.1.0

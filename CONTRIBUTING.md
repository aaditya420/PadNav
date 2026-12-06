# Contributing to PadNav

Thanks for helping make the couch a better place to use a PC! This guide covers how to set up the project,
the conventions the code follows, and how changes get reviewed and released.

By taking part you agree to follow the [Code of Conduct](CODE_OF_CONDUCT.md).

## Ways to contribute

- **Report bugs** with the [bug template](https://github.com/aaditya420/PadNav/issues/new/choose) — include your
  Windows build, controller and connection type, and log lines.
- **Suggest features** — describe what you want to do from the couch, not just the solution.
- **Improve docs** — README, troubleshooting tips, screenshots.
- **Send code** — pick an issue labelled `good first issue` or `help wanted`, or open an issue first for anything big so
  we can agree on the approach before you spend time on it.

Security problems: please don't open a public issue — see [SECURITY.md](SECURITY.md).

## Development setup

You need:

- Windows 10 (2004+) or Windows 11, x64
- [.NET 11 SDK](https://dotnet.microsoft.com/download) (the exact version is pinned in `global.json`)
- An editor: Visual Studio 2026, JetBrains Rider, or VS Code with the C# Dev Kit
- Optional: an Xbox controller, and [Inno Setup 6](https://jrsoftware.org/isinfo.php) to build the installer

```powershell
git clone https://github.com/aaditya420/PadNav.git
cd PadNav
dotnet build PadNav.slnx -c Release          # warnings are errors in Release
dotnet test --solution PadNav.slnx -c Release
dotnet run --project src/PadNav             # starts PadNav (tray icon + toast)
```

Close any installed PadNav first (tray → *Exit PadNav*, or `PadNav.exe --exit`) — only one copy runs at a time.

### Working without a controller

- The menu and stats screen accept the keyboard: arrows, Enter (A), Esc (B), Tab / Shift+Tab (RB / LB), S (stats).
- `PadNav.exe --menu` and `--stats` open those screens in the running copy.
- Input routing is fully unit-tested with fakes (`tests/PadNav.Core.Tests/Fakes`); most changes can be tested there.
- To see exactly what the app receives from a real controller, create an empty file
  `%LOCALAPPDATA%\PadNav\debug-input` — every controller state change is then written to `padnav.log`.

## Project layout

| Path | What lives there |
|---|---|
| `src/PadNav.Core` | Everything that isn't UI: controller polling, input routing and modes, game detection, launching, autostart, telemetry collectors, configuration, Win32 interop. |
| `src/PadNav` | The WPF app: composition root (`PadNavRuntime`), overlay windows, custom controls, tray icon. Thin by design. |
| `tests/PadNav.Core.Tests` | xUnit v3 tests for the core library. |
| `installer/` | Inno Setup script. |
| `build/` | Packaging, release-notes and icon scripts. |
| `docs/` | Architecture notes and README images. |

[docs/ARCHITECTURE.md](docs/ARCHITECTURE.md) explains how input flows from the controller to the screen and how the
stats collectors work.

## Coding guidelines

- **Keep logic in `PadNav.Core` and test it.** The app project should only create things, wire them together and draw.
  If you need something from WPF in the core, add an interface (see `IOverlay`, `IInputSink`, `IForegroundSource`).
- **Small, single-purpose classes.** Input modes, combos, the pointer, Alt+Tab and every stats area are separate classes;
  follow that pattern rather than growing a big one.
- **Style is enforced**: `.editorconfig` + analyzers run on every build, and Release builds treat warnings as errors.
  Before pushing, run:
  ```powershell
  dotnet format PadNav.slnx            # fixes formatting
  dotnet build PadNav.slnx -c Release  # must be warning-free
  dotnet test --solution PadNav.slnx -c Release
  ```
- File-scoped namespaces, `_camelCase` private fields, explicit culture when formatting numbers for display.
- Interop goes in `src/PadNav.Core/Native`, named after the Win32 API it wraps.
- Don't add network calls or telemetry. PadNav works fully offline.
- New NuGet packages go in `Directory.Packages.props` (central package management) and must have a licence compatible
  with MIT redistribution — update `THIRD-PARTY-NOTICES.md` when you add one.
- UI text: short, plain, readable from a sofa (≥ 18 px at 1080p).

### Tests

Name tests as sentences (`Holding_View_and_pressing_up_changes_volume_without_task_view`). Use the fakes in
`tests/PadNav.Core.Tests/Fakes` and the `PadDriver` helper to press buttons tick by tick. Bug fixes should come with a test
that fails without the fix.

## Branches, commits and pull requests

1. Fork the repo (or create a branch if you're a maintainer) from `main`: `feat/audio-tab`, `fix/alt-tab-release`, …
2. Make focused commits. Commit messages are free-form, but the **PR title must follow
   [Conventional Commits](https://www.conventionalcommits.org/)** because it becomes the squash-commit message:
   `feat(stats): show PCIe link width`, `fix(input): release Alt after switching windows`, `docs: add Plex tile example`.
   Allowed types: `feat`, `fix`, `docs`, `style`, `refactor`, `perf`, `test`, `build`, `ci`, `chore`, `revert`.
3. Open the pull request and fill in the template. Draft PRs are welcome for early feedback.

The PR title matters beyond style: it decides whether merging releases a new version (see [Releasing](#releasing)).

### What must pass before merging

`main` is protected. Every change lands through a pull request that is **squash-merged** (linear history), and needs:

| Check | What it does |
|---|---|
| **Build & test** | Release build with warnings as errors, all unit tests, and a self-contained portable package |
| **Code format** | `dotnet format --verify-no-changes` |
| **Installer builds** | Builds the Inno Setup installer |
| **CodeQL (csharp)**, **CodeQL (actions)** | Security and quality analysis of the code and the workflows |
| **Dependency review** | Blocks new dependencies with known vulnerabilities or copyleft licences |
| **PR title** | Conventional Commit format |

Plus: the branch must be up to date with `main`, all review conversations resolved, and **one approving review** from a
code owner. New pushes dismiss earlier approvals.

## Releasing

Releases are fully automatic — nobody tags or uploads anything. After every merge to `main`, the **Release** workflow
looks at the commit titles since the last release (`build/next-release.ps1`):

| Merged PR title | New version |
|---|---|
| `fix: …`, `perf: …` | patch (0.1.0 → 0.1.1) |
| `feat: …` | minor (0.1.0 → 0.2.0) |
| `feat!: …` or a `BREAKING CHANGE:` footer | major (minor while the version is 0.x) |
| `docs:`, `ci:`, `build:`, `chore:`, `refactor:`, `test:`, `style:` | no release |

When a release is due it runs the tests, builds the installer, portable zip and checksums, signs build provenance,
creates the `vX.Y.Z` tag and publishes the GitHub release with notes grouped from the commit titles. Several merges
before a release simply accumulate into the next one. To re-run a failed release, use *Run workflow* on the Release
workflow in the Actions tab.

## Regenerating assets

- README screenshots (sample data, no personal details): `dotnet run --project src/PadNav -c Release -- --render-screenshots docs/images`
- App icon: `pwsh ./build/make-icon.ps1`

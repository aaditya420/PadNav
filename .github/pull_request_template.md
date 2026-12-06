## What does this change?

<!-- One or two sentences. Link the issue it closes, e.g. "Closes #12". -->

## Type of change

- [ ] Bug fix
- [ ] New feature
- [ ] Refactor / cleanup (no behaviour change)
- [ ] Docs
- [ ] Build / CI

## How was it tested?

<!-- Unit tests added or updated? Tried with a real controller (which one, wired or Bluetooth)?
     Tried with the keyboard fallback (arrows / Enter / Esc in the menu)? -->

## Screenshots

<!-- For UI changes. `PadNav.exe --render-screenshots <folder>` renders the menu and stats screens. -->

## Checklist

- [ ] The PR title follows Conventional Commits (e.g. `feat(stats): show PCIe link width`)
- [ ] `dotnet build -c Release` has no warnings, `dotnet test` passes and `dotnet format --verify-no-changes` is clean
- [ ] Logic lives in `PadNav.Core` and has tests; the WPF app only wires it up
- [ ] README / CONTRIBUTING updated if behaviour, controls or settings changed
- [ ] `CHANGELOG.md` has an entry under **Unreleased** for user-visible changes

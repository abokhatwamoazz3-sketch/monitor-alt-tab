# Contributing to monitor-alt-tab

The goal: **Alt+Tab, but only for one monitor, and never in the way.**

- Rules go in `MonitorAltTab.Core` (no Windows calls) with a test: which windows are listed (`WindowRules`), which monitor a window is on (`Monitors`), the order (`SwitchList`), the highlight (`Selection`), hotkeys, settings.
- `src/MonitorAltTab.App` holds only what touches Windows: reading windows (`WindowSource`), the hotkeys, the optional keyboard hook (`AltTabHook`), the switcher window and the tray.
- The keyboard hook must stay small and fast: it runs for every key press on the PC. Anything slow goes to the switcher, not the hook.
- Alt+Tab take-over stays off by default.

Before a pull request:

```
dotnet test
dotnet build -c Release
```

Say whether you tried it on real Windows, with how many monitors and which Windows build.

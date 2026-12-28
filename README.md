# monitor-alt-tab

**Switch between the windows on one monitor only.** Press **Alt+\`** (the key above Tab) and you get a list of the windows on the monitor your mouse is on, nothing from the other screens. Keep Alt held, press \` again to move down (Shift+\` to move up), let go to switch. Like Alt+Tab, per monitor.

This answers [PowerToys issue #13154](https://github.com/microsoft/PowerToys/issues/13154) ("Alt+Tab for the current monitor"), open since 2021. Windows only has a taskbar setting for this, not one for Alt+Tab.

## Download

Get `monitor-alt-tab-windows.zip` from the [latest release](https://github.com/abokhatwamoazz3-sketch/monitor-alt-tab/releases/latest), unzip it anywhere, and double-click `Start.bat`. Nothing to install: .NET is built into the .exe. A small icon with two screens appears in the tray.

## How to use it

| Keys | What happens |
|---|---|
| **Alt+\`** | Open the list for the monitor the mouse is on. The window you used before this one is highlighted. |
| \` again (Alt still held) | Next window |
| Shift+\` (Alt still held) | Previous window |
| Let go of Alt | Switch to the highlighted window |
| Arrow keys, Tab, Home, End | Move the highlight |
| Enter or a click | Switch now |
| Esc | Close without switching |

Right-click the tray icon for **Settings** and **Start with Windows**.

**Settings:**

- **Hotkey**, for example ``Alt+` ``, `Ctrl+Alt+Tab` or `Win+F12`.
- **Which monitor:** the one the mouse is on (default) or the one with the window you were using.
- **Include minimized windows** (on by default). A minimized window is listed on the monitor it comes back to.
- **Take over Alt+Tab** (off by default). When on, Alt+Tab itself opens this list and Windows' own Alt+Tab does not appear. Leave it off if you want Alt+Tab to keep working the normal way; the Alt+\` hotkey works either way.

## Which windows are listed

The same kind of windows as in Windows' own Alt+Tab: shown, with a title, not a floating tool palette, not a dialog that belongs to another window, and not hidden on another virtual desktop. Each window goes to the monitor it covers most. Its own windows are never listed.

## Limits

- **Not tried on real Windows yet.** It builds and its rules are tested on Linux, and the Windows build is checked by GitHub Actions, but nobody has pressed the keys on a real PC. Please [open an issue](../../issues) with what you see.
- With **Take over Alt+Tab** on, it cannot take Alt+Tab while a program running as administrator is in front: Windows keeps those keys from normal programs, so you get Windows' own Alt+Tab there. Run monitor-alt-tab as administrator if you need it there too.
- If the app ever stops responding, Windows removes its keyboard hook by itself after a moment, so Alt+Tab cannot stay broken. Quitting the app also gives Alt+Tab back at once.
- It shows icons and titles, not live previews of the windows.
- Settings are in `%APPDATA%\monitor-alt-tab\settings.json`. **Start with Windows** writes one value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`. Nothing else is written.

## Build

Needs the .NET 8 SDK.

```
dotnet test
dotnet publish src/MonitorAltTab.App -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

## Project layout

```
src/MonitorAltTab.Core/   no Windows calls: which windows count, which monitor a window is on, order, hotkeys, settings
src/MonitorAltTab.App/    the Windows app: window list, hotkeys, optional Alt+Tab hook, switcher, tray
tests/                    xUnit tests for Core
```

## License

MIT. See [LICENSE](LICENSE).

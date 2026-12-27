# X4 Edge Shell

**Show the X4 Telemetry Live cockpit on a secondary screen — without ever stealing
focus from the game.**

X4 Edge Shell is a small Windows application that displays the
[X4 Telemetry Live](https://www.nexusmods.com/x4foundations/mods/2605) mod's page in
a full-screen window, with no browser bar and no tabs.

It exists because of one specific problem: the mod sends its commands to the game as
key presses, and a browser takes focus away from X4 the moment you click inside it.
Here, the window **never becomes active**, and keys are posted straight to the game's
window. You tap a cockpit button, X4 reacts, and your game never loses focus.

It was written for a **Corsair Xeneon Edge** (14.5", 2560 × 720, i.e. 32:9), but it
works on any screen — including a tablet or an ordinary second monitor.

---

## Contents

- [Features](#features)
- [Preview](#preview)
- [Requirements](#requirements)
- [Installation](#installation)
- [Building from source](#building-from-source)
- [Usage](#usage)
- [Shortcuts](#shortcuts)
- [Settings](#settings)
- [Troubleshooting](#troubleshooting)
- [How it works](#how-it-works)
- [Distributing the application](#distributing-the-application)
- [Credits and licence](#credits-and-licence)

---

## Features

- **Full-screen window with no chrome** — no border, no address bar, no tab. To you
  it is an application, not a web page.
- **Game focus is preserved** — the window never activates, not even on click.
- **Direct key relay** — commands are posted to X4's window.
- **Automatic placement** — the window lands on the screen with the requested
  resolution, without depending on its number.
- **Shortcut bar** — a discreet reminder at the bottom, leaving the cockpit intact.
- **Clean shutdown** — the mod's server is stopped together with the application.
- **Portable** — no installer, no registry entry, no system files touched.

---

## Preview

```
┌──────────────────────────────────────────────────────┐
│                                                      │
│           the mod's cockpit, full screen             │
│                                                      │
├──────────────────────────────────────────────────────┤
│  Ctrl+Shift+Q close   Ctrl+Shift+H hide     …        │
└──────────────────────────────────────────────────────┘
```

---

## Requirements

| Item | Note |
|---|---|
| Windows | 10 or 11, 64-bit |
| X4: Foundations | with the **X4 Telemetry Live** mod installed |
| Mod server | `X4Telemetry_Server.exe`, started before the application |
| WebView2 Runtime | present on Windows 11; otherwise install it (free, Microsoft) |
| To build | Visual Studio 2022 or 2026, **.NET desktop development** workload |

> The application does **not** replace the mod or its server. It displays their page:
> both must be installed and the server must be running.
>
> **This is also what causes the "site not reachable" error** — without the server
> running there is no page to display, whatever the port.

---

## Installation

### From a provided executable

1. Unzip the archive wherever you like.
2. Run `X4EdgeShell.exe`.

No installation, no administrator rights.

### First launch

A `X4EdgeShell.json` file is created next to the executable. Open it and check two
values:

```json
{
  "serverUrl": "http://localhost:8080/",
  "monitorIndex": 0
}
```

- `serverUrl` — the address printed by the mod server's console
- `monitorIndex` — the target screen (`0` = first, `1` = second)

### How the window picks its screen

Placement happens in two steps, in this order:

1. **By resolution** — `targetWidth` and `targetHeight` (2560 × 720 by default). The
   screen whose resolution matches exactly is the one chosen.
2. **By number** — `monitorIndex`, used only when no screen matches the requested
   resolution.

These defaults target a **Corsair Xeneon Edge** (2560 × 720). If your secondary screen
has a different resolution, `monitorIndex` will have no effect: the window opens on
your main screen.

**Two ways to target your screen:**

- Enter its exact resolution in `targetWidth` and `targetHeight` — the reliable method,
  independent of connection order.
- Or set `monitorIndex` to `-1`: the window is centred, and you drag it to the screen
  you want.

---

## Building from source

### What you need

- **Visual Studio 2022 or 2026** with the *.NET desktop development* workload
- The **.NET 8 SDK** (included in an up-to-date Visual Studio)

### Steps

1. Open `X4EdgeShell.sln` in Visual Studio.
2. Select **Release** and **x64** in the toolbar.
3. **Build ▸ Build Solution** (`Ctrl+Shift+B`).
4. The executable is in:

```
X4EdgeShell\bin\x64\Release\net8.0-windows\win-x64\X4EdgeShell.exe
```

From the command line:

```bash
dotnet build -c Release
```

---

## Usage

### Start-up order

1. Run `X4Telemetry_Server.exe` — leave its console open.
2. Run `X4EdgeShell.exe`.
3. Launch X4: Foundations and load a game.

The cockpit follows the ship you are flying automatically.

### Closing

Use `Ctrl+Shift+Q`. The application then shuts the mod server down as well, if it is
still running.

---

## Shortcuts

| Shortcut | Action |
|---|---|
| `Ctrl+Shift+Q` | Close the cockpit and the mod server |
| `Ctrl+Shift+H` | Hide or show the window |
| `Ctrl+Shift+R` | Reload the cockpit page |
| `Ctrl+Shift+F` | Toggle full screen / windowed |

These shortcuts are registered system-wide: they work even while X4 is in the
foreground.

---

## Settings

The `X4EdgeShell.json` file sits next to the executable.

| Field | Default | Purpose |
|---|---|---|
| `serverUrl` | `http://localhost:8080/` | Address of the mod server |
| `monitorIndex` | `0` | Target screen (`-1` = choose by hand) |
| `targetWidth` | `2560` | Width of the target screen (takes priority over `monitorIndex`) |
| `targetHeight` | `720` | Height of the target screen |
| `showOnStart` | `true` | Show the window at start-up |
| `hideWhenGameFocused` | `false` | Hide while X4 is in the foreground |
| `targetProcessName` | `X4` | Name of the game's process |
| `serverPath` | *(empty)* | Server folder (optional: otherwise found by name) |
| `stopServerOnExit` | `true` | Stop the server on exit |
| `keyHoldMs` | `60` | How long a key press is held |
| `pollIntervalMs` | `400` | How often the X4 window is looked for |

To return to the defaults, delete the file: it is recreated on the next launch.

---

## Troubleshooting

### "Site not reachable" — the most common cause

If the application shows an error page such as **"site not reachable"**, **"this page
can't be reached"** or **"cockpit unreachable"**, the cause is almost always the same:
**the mod server is not running**.

The application does not display its own interface — it displays the page served by
`X4Telemetry_Server.exe`. Without it, there is nothing to show.

**What to check, in order:**

1. Is `X4Telemetry_Server.exe` running? Its console must be open.
2. Does the console show `Cockpit available at:` followed by an address?
3. Does that address match `serverUrl` in `X4EdgeShell.json`? By default:
   `http://localhost:8080/`.
4. Did the server fail to start? Its console then reads
   `Could not start the web server on port …` — another program is using the port,
   which must be changed in the server's `config.json`.

### Other symptoms

| Symptom | Likely cause |
|---|---|
| "Site not reachable" / page unresolvable | The mod server is not running (see above) |
| Black screen, "cockpit unreachable" | The mod server is not running |
| The window appears nowhere | Wrong `monitorIndex` — set it to `-1` to choose by hand |
| Text looks blurry | The DPI manifest is not taking effect: rebuild |
| Cockpit buttons do nothing | X4 is not the active window, or the key is unbound in the game |
| No shortcut responds | Another application already uses that combination |
| "WebView2 Runtime not found" | Install Microsoft's Evergreen runtime |

### Console landmarks

The server console shows its state continuously. The line
`X4 connected, receiving telemetry` confirms that the game and the server are talking
to each other.

---

## How it works

### Focus, preserved in two steps

**The window never activates.** It is created with the extended style
`WS_EX_NOACTIVATE` and `ShowActivated="False"`. Windows therefore never activates it,
and X4 stays the active window throughout.

**Keys are posted, not simulated.** `KeyRelay.cs` finds X4's window with
`EnumWindows`, then addresses keys to it with `PostMessage`:

```csharp
PostMessage(hwndX4, WM_KEYDOWN, vk, scan);
PostMessage(hwndX4, WM_KEYUP,   vk, scan);
```

A posted message lands in the target window's queue without that window being
activated: X4 handles the key, your window does not move.

### The bottom bar, and the WebView2 trap

WebView2 is a native surface: it systematically covers whatever WPF draws on top of
it. The shortcut bar is therefore placed **beside** the cockpit, in a second grid row
— never overlaid on it.

---

## Distributing the application

### What the archive contains

The application is portable: nothing to install, nothing registered in the system.
Two folders created in use, and that is all:

- `X4EdgeShell.json` — your settings, next to the executable
- `%LOCALAPPDATA%\X4EdgeShell\` — the WebView2 cache

### Self-contained executable

So users do not need to install .NET:

```bash
dotnet publish -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true
```

The archive then grows from a few hundred kilobytes to around sixty megabytes, but it
starts on any Windows machine.

> The **WebView2 Runtime** is still required and is not included. Install it from
> Microsoft's site if it is missing.

### What to ship

- The executable, or the full sources with the solution file
- This notice
- A reminder: the X4 Telemetry Live mod and its server are **not** included

---

## Credits and licence

- **X4 Telemetry Live** — [Adrian_Wir](https://www.nexusmods.com/x4foundations/mods/2605),
  MIT licence. The mod, its server and its cockpits are his work.
- **SirNukes Mod Support APIs** — SirNuke. Required by the mod, unmodified.
- **WebView2** — Microsoft, for the embedded rendering engine.
- **X4: Foundations** © EGOSOFT. This project is affiliated with neither EGOSOFT nor
  Corsair.

---

*Born from one need: playing X4 on a 32:9 secondary screen without the cockpit
stealing steering focus.*

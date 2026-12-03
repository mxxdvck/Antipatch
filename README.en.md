<p align="center">
  <img src="assets/icon.png" width="88" alt="">
</p>

<h1 align="center">Antipatch</h1>

<p align="center">
  A tiny local patch for Google Antigravity that removes the<br>
  "Your current account is not eligible" wall.
</p>

<p align="center">
  <a href="README.md">Русский</a> · <b>English</b>
</p>

<p align="center">
  <a href="https://github.com/mxxdvck/antipatch/releases/latest"><img src="https://img.shields.io/github/v/release/mxxdvck/antipatch?style=flat-square" alt="Release"></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%2F11-0078D6?style=flat-square" alt="Windows">
  <img src="https://img.shields.io/badge/size-~56%20KB-brightgreen?style=flat-square" alt="Size">
  <img src="https://img.shields.io/badge/license-MIT-blue?style=flat-square" alt="MIT">
</p>

> **Do I need to run it after every reboot?**
> No. The patch lives in the file. After an Antigravity update you do — unless you run `Antipatch.exe --install` once, and then it happens automatically.

## Why

Antigravity checks account eligibility on the client. When the check fails, the app stops at the "not eligible" screen before you can use it. Antipatch removes that local gate.

## What it does

Antipatch changes **23 occurrences** of the string `ineligible` to `inexigible` inside `language_server.exe`. The client no longer recognises the ineligibility payload and continues to the normal UI.

- Single ~56 KB executable, no installer
- No network code, no proxy, no DNS, no telemetry
- Does not change your IP
- Does not need administrator rights
- Reversible with one command

## Download

Grab the latest `Antipatch.exe` from [Releases](https://github.com/mxxdvck/antipatch/releases/latest). Every release ships with a SHA256 file.

## Background mode (recommended)

Once:

```text
Antipatch.exe --install
```

What it does:

- copies Antipatch to `%LOCALAPPDATA%\Antipatch`;
- creates a Startup shortcut;
- starts a tray watcher;
- re-applies the patch after every Antigravity update.

No more clicking. The patch also survives reboots.

Remove: `Antipatch.exe --uninstall`. Check: `Antipatch.exe --status`.

## One-shot use

1. Close Antigravity.
2. Run `Antipatch.exe`.
3. It patches the app and launches it.

If you do not want a background process but still want re-patching on launch, run `Antipatch.exe --shortcut` and launch Antigravity through the **Antigravity (Antipatch)** shortcut.

## Restore

```text
Antipatch.exe --restore
```

The app must be closed.

## CLI

```text
Antipatch.exe                 Patch if needed and launch Antigravity
Antipatch.exe --check         Show patch status and the Antigravity version
Antipatch.exe --restore       Restore original strings
Antipatch.exe --no-launch     Patch without launching
Antipatch.exe --silent        Do not show message boxes
Antipatch.exe --shortcut      Create an "Antigravity (Antipatch)" shortcut
Antipatch.exe --install       Install the background watcher (starts at logon)
Antipatch.exe --uninstall     Remove the background watcher
Antipatch.exe --status        Show background watcher status
Antipatch.exe --watch         Run the background watcher (used by --install)
Antipatch.exe --app <dir>     Use a specific install folder
Antipatch.exe --version       Show version
Antipatch.exe --help          Show help
```

Exit codes: `0` ok, `1` error, `2` Antigravity not found, `3` unsupported version, `4` Antigravity is running.

Log: `%LOCALAPPDATA%\Antipatch\patch.log`; background mode also writes `watch.log`.

## How it works

```text
before   ineligible
after    inexigible
         ^ first l -> x
```

The language server uses these strings to parse the account eligibility response. Once the client cannot match them, the ineligible branch is never taken and the app opens normally. No machine code is rewritten, no external service is involved.

## Safety

- **No network.** The executable never opens a socket.
- **No admin.** It writes only to the current user's Antigravity folder.
- **No background by default.** The one-shot mode runs, patches, launches and exits.
- **Optional watcher.** `--install` adds a tray watcher; it never opens a socket.
- **Auditable.** The whole tool is one C# file in [`src/Antipatch.cs`](src/Antipatch.cs).
- **Reversible.** `--restore` puts the original strings back.

## Build

Requirements: Windows 10/11 and .NET Framework 4.x (built into Windows).

```powershell
./build.ps1
```

The executable is written to `dist\Antipatch.exe`.

## Notes

- Windows Defender may warn about an unsigned executable. Build it yourself or verify the SHA256 from the release.
- Antipatch patches every Antigravity installation it finds, including extra copies listed in the registry.
- If a future Antigravity build changes the marker strings, the tool reports `Patch markers not found` instead of touching the file. The log shows exactly what happened.
- Antipatch does not change your IP and is not a VPN. If your network blocks Google, use your own VPN separately.
- Antipatch does not update itself. It is a single file; download a new release when needed. The watcher only handles Antigravity updates.

## FAQ

- **Do I need to run it after a reboot?** No. The patch is already in the file.
- **And after an Antigravity update?** If `--install` is set up, it re-patches by itself. Otherwise run Antipatch.
- **Does it stay in memory?** Only with `--install`. The one-shot mode exits immediately.
- **Does it change my IP?** No. It only edits strings in a local file.

## Disclaimer

Antipatch is an unofficial community tool. It is not affiliated with, endorsed by, or supported by Google. Antigravity is a trademark of Google LLC. Use at your own risk.

## License

MIT

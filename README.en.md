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
  <img src="https://img.shields.io/badge/size-~48%20KB-brightgreen?style=flat-square" alt="Size">
  <img src="https://img.shields.io/badge/license-MIT-blue?style=flat-square" alt="MIT">
</p>

## Why

Antigravity checks account eligibility on the client. When the check fails, the app stops at the "not eligible" screen before you can use it. Antipatch removes that local gate.

## What it does

Antipatch changes **23 occurrences** of the string `ineligible` to `inexigible` inside `language_server.exe`. The client no longer recognises the ineligibility payload and continues to the normal UI.

- Single ~48 KB executable, no installer
- No network code, no proxy, no DNS, no telemetry
- Does not change your IP
- Does not need administrator rights
- Reversible with one command

## Download

Grab the latest `Antipatch.exe` from [Releases](https://github.com/mxxdvck/antipatch/releases/latest). Every release ships with a SHA256 file.

## Use

1. Close Antigravity.
2. Run `Antipatch.exe`.
3. It patches the app and launches it.

To keep the patch after Antigravity updates, use `Antipatch.exe` as your Antigravity shortcut. Every launch checks the file and re-applies the patch if an update replaced it.

Run `Antipatch.exe --shortcut` once. It copies itself to `%LOCALAPPDATA%\Antipatch` and creates an **Antigravity (Antipatch)** shortcut on the Desktop and in the Start Menu. Launch Antigravity through that shortcut; the downloaded file can be deleted afterwards.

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
Antipatch.exe --app <dir>     Use a specific install folder
Antipatch.exe --version       Show version
Antipatch.exe --help          Show help
```

Exit codes: `0` ok, `1` error, `2` Antigravity not found, `3` unsupported version, `4` Antigravity is running.

Log: `%LOCALAPPDATA%\Antipatch\patch.log`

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
- **No background service.** It runs, patches, launches and exits.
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

## Disclaimer

Antipatch is an unofficial community tool. It is not affiliated with, endorsed by, or supported by Google. Antigravity is a trademark of Google LLC. Use at your own risk.

## License

MIT

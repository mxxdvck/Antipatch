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
  <a href="https://github.com/mxxdvck/Antipatch/releases/latest"><img src="https://img.shields.io/github/v/release/mxxdvck/Antipatch?style=flat-square" alt="Release"></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%2F11-0078D6?style=flat-square" alt="Windows">
  <img src="https://img.shields.io/badge/license-MIT-blue?style=flat-square" alt="MIT">
</p>

## Download

[Latest release](https://github.com/mxxdvck/Antipatch/releases/latest). Single file, no installer.

## Install (background)

```text
Antipatch.exe --install
```

Once. After that Antipatch will:

- copy itself to `%LOCALAPPDATA%\Antipatch`;
- add itself to startup and sit in the tray;
- re-apply the patch after every Antigravity update.

Launch Antigravity as usual. Remove: `Antipatch.exe --uninstall`.

## Without background

1. Close Antigravity.
2. Run `Antipatch.exe`.
3. It patches the app and launches it.

## Restore

```text
Antipatch.exe --restore
```

The app must be closed. Full command list: `Antipatch.exe --help`.

## How it works

Antipatch changes 23 occurrences of the string `ineligible` to `inexigible` inside `language_server.exe`. The client no longer recognises the ineligibility payload and opens the normal UI.

No network, no proxy, no telemetry, no IP changes. One C# file: [`src/Antipatch.cs`](src/Antipatch.cs).

## Build (optional)

From the repo root, no PowerShell:

```bat
if not exist dist mkdir dist
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:dist\Antipatch.exe /win32icon:assets\icon.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll src\Antipatch.cs src\AssemblyInfo.cs
```

## FAQ

- **Do I need to run it after a reboot?** No, the patch is already in the file.
- **After an Antigravity update?** With `--install` it re-patches itself; otherwise run Antipatch.
- **Does it change my IP?** No.
- **Where is the log?** `%LOCALAPPDATA%\Antipatch\patch.log`.

## Disclaimer

Unofficial community tool. Not affiliated with, endorsed by, or supported by Google. Antigravity is a trademark of Google LLC. Use at your own risk.

## License

MIT

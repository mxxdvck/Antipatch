# Changelog

## 1.0.1 — 2026-12-03

- Added `--shortcut`: copies the tool to `%LOCALAPPDATA%\Antipatch` and creates
  "Antigravity (Antipatch)" shortcuts on the Desktop and in the Start Menu.
- `--check` now shows the installed Antigravity version.
- Russian README is the main page; English moved to `README.en.md`.

## 1.0.0 — 2026-12-03

- Initial release.
- Patches 23 `ineligible` strings in `language_server.exe`.
- CLI: `--check`, `--restore`, `--no-launch`, `--silent`, `--app`, `--version`.
- Single-file Windows executable, no network, no proxy, no IP changes.
- Re-applies after Antigravity updates when launched through the same shortcut.

<p align="center">
  <img src="assets/icon.png" width="88" alt="">
</p>

<h1 align="center">Antipatch</h1>

<p align="center">
  Крошечный локальный патч для Google Antigravity, который убирает<br>
  экран «Your current account is not eligible».
</p>

<p align="center">
  <b>Русский</b> · <a href="README.en.md">English</a>
</p>

<p align="center">
  <a href="https://github.com/mxxdvck/Antipatch/releases/latest"><img src="https://img.shields.io/github/v/release/mxxdvck/Antipatch?style=flat-square" alt="Release"></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%2F11-0078D6?style=flat-square" alt="Windows">
  <img src="https://img.shields.io/badge/license-MIT-blue?style=flat-square" alt="MIT">
</p>

## Скачать

[Последний релиз](https://github.com/mxxdvck/Antipatch/releases/latest). Один файл, без установщика.

## Установка (фон)

```text
Antipatch.exe --install
```

Один раз. Дальше Antipatch сам:

- копируется в `%LOCALAPPDATA%\Antipatch`;
- прописывается в автозагрузку и висит в трее;
- возвращает патч после каждого обновления Antigravity.

Запускай Antigravity как обычно. Убрать: `Antipatch.exe --uninstall`.

## Без фона

1. Закрыть Antigravity.
2. Запустить `Antipatch.exe`.
3. Патч применится, Antigravity запустится.

## Откат

```text
Antipatch.exe --restore
```

Antigravity должен быть закрыт. Полный список команд: `Antipatch.exe --help`.

## Как это работает

Antipatch меняет 23 вхождения строки `ineligible` на `inexigible` в файле `language_server.exe`. Клиент перестаёт распознавать ответ «не положено» и открывает обычный интерфейс.

Без сети, без прокси, без телеметрии и без смены IP. Один файл C#: [`src/Antipatch.cs`](src/Antipatch.cs).

## Сборка (необязательно)

Из корня репозитория, без PowerShell:

```bat
if not exist dist mkdir dist
%WINDIR%\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /out:dist\Antipatch.exe /win32icon:assets\icon.ico /r:System.Windows.Forms.dll /r:System.Drawing.dll src\Antipatch.cs src\AssemblyInfo.cs
```

## Вопросы

- **Нужно ли запускать после перезагрузки?** Нет, патч уже в файле.
- **А после обновления Antigravity?** Если стоит `--install` — сам. Если нет — запусти Antipatch.
- **Меняет ли IP?** Нет.
- **Где лог?** `%LOCALAPPDATA%\Antipatch\patch.log`.

## Дисклеймер

Неофициальный инструмент сообщества. Не связан с Google, не одобрен ей. Antigravity — торговая марка Google LLC. Используй на свой риск.

## Лицензия

MIT

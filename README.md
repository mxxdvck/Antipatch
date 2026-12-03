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
  <a href="https://github.com/mxxdvck/antipatch/releases/latest"><img src="https://img.shields.io/github/v/release/mxxdvck/antipatch?style=flat-square" alt="Release"></a>
  <img src="https://img.shields.io/badge/platform-Windows%2010%2F11-0078D6?style=flat-square" alt="Windows">
  <img src="https://img.shields.io/badge/size-~56%20KB-brightgreen?style=flat-square" alt="Size">
  <img src="https://img.shields.io/badge/license-MIT-blue?style=flat-square" alt="MIT">
</p>

> **Нужно ли запускать после каждой перезагрузки?**
> Нет. Патч хранится в файле. После обновления Antigravity — да, но если один раз выполнить `Antipatch.exe --install`, всё происходит само.

## Зачем

Antigravity проверяет доступность аккаунта на стороне клиента. Если проверка не проходит, приложение останавливается на экране «not eligible» и дальше не пускает. Antipatch убирает этот локальный барьер.

## Что делает

Antipatch меняет **23 вхождения** строки `ineligible` на `inexigible` в файле `language_server.exe`. Клиент перестаёт распознавать ответ о недоступности и открывает обычный интерфейс.

- Один файл ~56 КБ, без установщика
- Нет сетевого кода, прокси, DNS и телеметрии
- Не меняет IP
- Не требует прав администратора
- Откатывается одной командой

## Скачать

Последний `Antipatch.exe` — в [Releases](https://github.com/mxxdvck/antipatch/releases/latest). К каждому релизу приложен SHA256.

## Фоновый режим (рекомендуется)

Один раз:

```text
Antipatch.exe --install
```

Что произойдёт:

- Antipatch скопируется в `%LOCALAPPDATA%\Antipatch`;
- создастся ярлык в автозагрузке;
- в трее запустится watcher;
- после каждого обновления Antigravity он сам вернёт патч.

Больше ничего нажимать не нужно: патч сохраняется и между перезагрузками.

Убрать: `Antipatch.exe --uninstall`. Проверить: `Antipatch.exe --status`.

## Разовый запуск

1. Закрыть Antigravity.
2. Запустить `Antipatch.exe`.
3. Патч применится, Antigravity запустится.

Если не хочешь фон, но хочешь автопатч при запуске — выполни `Antipatch.exe --shortcut` и запускай Antigravity через ярлык **Antigravity (Antipatch)**.

## Откат

```text
Antipatch.exe --restore
```

Antigravity должен быть закрыт.

## CLI

```text
Antipatch.exe                 Патч (если нужно) и запуск Antigravity
Antipatch.exe --check         Показать состояние патча и версию Antigravity
Antipatch.exe --restore       Вернуть оригинальные строки
Antipatch.exe --no-launch     Патч без запуска приложения
Antipatch.exe --silent        Без окон с сообщениями
Antipatch.exe --shortcut      Создать ярлык "Antigravity (Antipatch)"
Antipatch.exe --install       Поставить фоновый watcher (автозапуск при входе)
Antipatch.exe --uninstall     Убрать фоновый watcher
Antipatch.exe --status        Показать статус фонового watcher
Antipatch.exe --watch         Запустить watcher (используется --install)
Antipatch.exe --app <dir>     Указать папку установки
Antipatch.exe --version       Показать версию
Antipatch.exe --help          Показать справку
```

Коды выхода: `0` успех, `1` ошибка, `2` Antigravity не найден, `3` неподдерживаемая версия, `4` Antigravity запущен.

Лог: `%LOCALAPPDATA%\Antipatch\patch.log`, для фонового режима — ещё `watch.log`.

## Как это работает

```text
было    ineligible
стало   inexigible
        ^ первая l -> x
```

Language server использует эти строки, чтобы разобрать ответ о доступности аккаунта. Когда клиент не может их сопоставить, ветка «не положено» не срабатывает и приложение открывается как обычно. Машинный код не переписывается, внешние сервисы не задействованы.

## Безопасность

- **Нет сети.** Исполняемый файл не открывает сокеты.
- **Без админа.** Пишет только в папку Antigravity текущего пользователя.
- **Без фона по умолчанию.** Обычный запуск: проверил, пропатчил, запустил, вышел.
- **Фоновый watcher — по желанию.** Включается `--install`, живёт в трее, в сеть не ходит.
- **Проверяемо.** Весь инструмент — один файл C#: [`src/Antipatch.cs`](src/Antipatch.cs).
- **Обратимо.** `--restore` возвращает исходные строки.

## Сборка

Нужны Windows 10/11 и .NET Framework 4.x (встроен в Windows).

```powershell
./build.ps1
```

Готовый файл появится в `dist\Antipatch.exe`.

## Заметки

- Windows Defender может ругаться на неподписанный exe. Собери сам или сверь SHA256 из релиза.
- Antipatch патчит все найденные установки Antigravity, включая копии из реестра.
- Если будущая версия Antigravity сменит строки, инструмент напишет `Patch markers not found` и не тронет файл. В логе будет видно, что произошло.
- Antipatch не меняет IP и не является VPN. Если сеть блокирует Google — используй свой VPN отдельно.
- Antipatch не обновляет сам себя: это один файл, новая версия скачивается вручную. Для обновлений Antigravity есть фоновый watcher.

## Частые вопросы

- **Нужно ли запускать после перезагрузки?** Нет. Патч уже в файле.
- **А после обновления Antigravity?** Если стоит `--install` — сам. Если нет — запусти Antipatch.
- **Он всё время висит в памяти?** Только если включён `--install`. Обычный режим завершается сразу.
- **Меняет ли IP?** Нет. Это только правка строк в локальном файле.

## Дисклеймер

Antipatch — неофициальный инструмент сообщества. Он не связан с Google, не одобрен и не поддерживается ей. Antigravity — торговая марка Google LLC. Используй на свой риск.

## Лицензия

MIT

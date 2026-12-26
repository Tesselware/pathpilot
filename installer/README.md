# Установка PathPilot 0.1.0

## Portable ZIP

Portable-пакет не меняет системные настройки и не требует прав администратора. Распакуйте `release/PathPilot-0.1.0-win-x64.zip` в выбранную папку и запустите `PathPilot.exe`.

## Inno Setup

Исходник установщика находится в `installer/PathPilot.iss`. Скрипт ставит приложение в профиль текущего пользователя.

Если Inno Setup 6 установлен и `ISCC.exe` доступен в PATH, выполните:

```powershell
powershell -NoProfile -File .\scripts\build-installer.ps1 -Force
```

Если компилятор не найден, скрипт всё равно создаёт portable ZIP и оставляет `.iss` для локальной сборки.

## Пути установки

- Установщик Inno Setup использует `%LocalAppData%\Programs\Tesselware\PathPilot`.
- Portable-версия запускается из папки, выбранной пользователем.
- Настройки и сохранение workspace в версии 0.1.0 ещё не используются.

## Удаление

Для установленной версии откройте Windows Settings, раздел Apps, найдите `Tesselware PathPilot` и выберите Uninstall. Portable-версия удаляется удалением распакованной папки.

## Ограничения

- Требуется Windows 10 22H2 или Windows 11 и .NET 8 Desktop Runtime.
- MVP работает в режиме только чтение.
- Установщик не запрашивает elevation, поскольку используется пользовательский каталог.

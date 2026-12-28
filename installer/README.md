# Установка PathPilot 0.2.0

## Portable ZIP

Portable-пакет не меняет системные настройки и не требует прав администратора. Распакуйте `release/PathPilot-0.2.0-win-x64.zip` в выбранную папку и запустите `PathPilot.exe`.

## Inno Setup

Исходник установщика находится в `installer/PathPilot.iss`. Скрипт ставит приложение в профиль текущего пользователя.

Если Inno Setup 6 установлен и `ISCC.exe` доступен в PATH, выполните:

```powershell
powershell -NoProfile -File .\scripts\build-installer.ps1 -Force
```

Если Inno Setup не найден, скрипт использует встроенный Windows IExpress и создаёт `release/installer/PathPilot-0.2.0-win-x64-setup.exe`. Если IExpress также недоступен, скрипт оставляет portable ZIP и исходник `.iss`.

## Пути установки

- Установщик Inno Setup использует `%LocalAppData%\Programs\Tesselware\PathPilot`.
- Portable-версия запускается из папки, выбранной пользователем.
- Настройки и сохранение workspace в версии 0.2.0 ещё не используются.

## Удаление

Для установленной версии откройте Windows Settings, раздел Apps, найдите `Tesselware PathPilot` и выберите Uninstall. Portable-версия удаляется удалением распакованной папки.

## Ограничения

- Требуется Windows 10 22H2 или Windows 11 и .NET 8 Desktop Runtime.
- Write-операции используют preview, подтверждение, backup и undo.
- Установщик не запрашивает elevation, поскольку используется пользовательский каталог.


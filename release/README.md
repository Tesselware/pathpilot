# PathPilot 0.2.0 release

## Артефакты

- `PathPilot-0.2.0-win-x64.zip` содержит portable-сборку для Windows x64.
- `PathPilot-0.2.0-win-x64-setup.exe` создаётся из `installer/PathPilot.iss`, если в среде доступен Inno Setup 6.

## Сборка

```powershell
powershell -NoProfile -File .\scripts\package.ps1 -Force
powershell -NoProfile -File .\scripts\build-installer.ps1 -Force
```

По умолчанию публикация использует Release, `win-x64` и framework-dependent runtime. Для portable ZIP нужен установленный .NET 8 Desktop Runtime.


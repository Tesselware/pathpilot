<p align="center">
  <img src="https://raw.githubusercontent.com/Tesselware/.github/main/assets/tesselware-mark.svg" width="72" alt="Tesselware" />
</p>
# PathPilot 0.2.0
[Product page](https://tesselware.github.io/site/apps/pathpilot/) · [Latest release](https://github.com/Tesselware/pathpilot/releases/latest) · [Actions](https://github.com/Tesselware/pathpilot/actions)


PathPilot показывает содержимое локальных папок Windows в интерфейсе Fluent UI с вкладками, поиском и панелью сведений. Версия 0.2.0 также поддерживает подтверждённые операции создания папок, rename и удаления с backup/undo.

## Текущий MVP

- нативное WPF-окно на .NET 8;
- light и dark theme;
- вкладки с собственной историей назад и вперёд;
- домашняя папка, Desktop, Documents, Downloads, Pictures, Music и Videos;
- список файлов и папок с датой изменения и размером;
- поиск по имени в текущем каталоге;
- inspector выбранного элемента;
- loading, empty и error states;
- preview, confirmation, backup и undo для файловых операций;
- multi-select и PathPilot clipboard для copy/cut/paste;
- локальные настройки, recent paths и favorites;
- профиль и compact mode;
- onboarding первого запуска и локальный error log;
- клавиатурные сочетания `Ctrl+L`, `Ctrl+T`, `Ctrl+W`, `Alt+Left`, `Alt+Right` и `F5`.

Запуск внешних приложений, сетевые источники и синхронизация пока отключены. Write-операции доступны только через preview и confirmation dialog.

## Бренд и версия

PathPilot выпускается под временным брендом Tesselware Labs. Версия MVP — `0.2.0`.

## Требования

- Windows 10 22H2 или Windows 11;
- .NET 8 SDK;
- Windows Desktop Runtime 8 для запуска опубликованной сборки.

## Запуск

```powershell
dotnet restore .\PathPilot.sln
dotnet build .\PathPilot.sln
dotnet run --project .\src\PathPilot\PathPilot.csproj
```

## Тесты

```powershell
dotnet test .\PathPilot.sln
```

Unit-тесты покрывают перечисление каталога, сортировку папок перед файлами, missing directory, операции и persistence.

## Release build

```powershell
dotnet publish .\src\PathPilot\PathPilot.csproj `
  --configuration Release `
  --runtime win-x64 `
  --self-contained false `
  --output .\artifacts\win-x64
```

## Документация

- `docs/architecture.md` описывает слои, Windows API и план данных.
- `docs/ux-ui.md` описывает Fluent UI, состояния и клавиатурную навигацию.
- `docs/threat-model.md` фиксирует безопасные границы локального write-flow.
- `ROADMAP.md` содержит порядок следующих этапов.
- `LICENSE` содержит лицензию MIT.
- `PRIVACY.md` описывает локальную обработку данных.
- `RELEASE_NOTES_0.2.0.md` перечисляет изменения релиза.
- `installer/README.md` описывает portable и Inno Setup варианты.

## Ограничение среды

WinUI 3 workload не был установлен в рабочей среде. Поэтому релиз использует WPF на .NET 8 с нативным окном Windows и локальными Fluent-токенами без внешней UI-библиотеки.





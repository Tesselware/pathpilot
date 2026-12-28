# PathPilot 0.1.0
[Product page](https://tesselware.github.io/site/apps/pathpilot/) · [Latest release](https://github.com/Tesselware/pathpilot/releases/latest) · [Actions](https://github.com/Tesselware/pathpilot/actions)


PathPilot показывает содержимое локальных папок Windows в интерфейсе Fluent UI с вкладками, поиском и панелью сведений. Это read-only файловый менеджер Tesselware Labs.

## Текущий MVP

- нативное WPF-окно на .NET 8;
- light и dark theme;
- вкладки с собственной историей назад и вперёд;
- домашняя папка, Desktop, Documents, Downloads, Pictures, Music и Videos;
- список файлов и папок с датой изменения и размером;
- поиск по имени в текущем каталоге;
- read-only inspector;
- loading, empty и error states;
- клавиатурные сочетания `Ctrl+L`, `Ctrl+T`, `Ctrl+W`, `Alt+Left`, `Alt+Right` и `F5`.

Изменение файлов, запуск внешних приложений, корзина, сетевые источники и синхронизация пока отключены.

## Бренд и версия

PathPilot выпускается под временным брендом Tesselware Labs. Версия MVP — `0.1.0`.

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

Unit-тесты покрывают read-only перечисление каталога, сортировку папок перед файлами и сообщение об отсутствующем каталоге.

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
- `docs/threat-model.md` фиксирует безопасные границы read-only MVP.
- `ROADMAP.md` содержит порядок следующих этапов.
- `LICENSE` содержит лицензию MIT.
- `PRIVACY.md` описывает локальную обработку данных.
- `installer/README.md` описывает portable и Inno Setup варианты.

## Ограничение среды

WinUI 3 workload не был установлен в рабочей среде. Поэтому MVP использует WPF на .NET 8 с нативным окном Windows и локальными Fluent-токенами без внешней UI-библиотеки.




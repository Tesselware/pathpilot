# Архитектура PathPilot

## Решение для MVP

PathPilot собран как WPF-приложение на .NET 8. В среде разработки доступны .NET 8 и Windows Desktop Runtime, а WinUI 3 workload отсутствует. WPF даёт нативное окно Windows, системную клавиатурную навигацию и рабочую сборку без установки дополнительного workload. Визуальный слой использует собственные Fluent-токены в `Themes/Light.xaml`, `Themes/Dark.xaml` и `Themes/Controls.xaml`.

UI отделён от файловой системы контрактом `IFileSystemService`. Текущая реализация перечисляет содержимое локальной папки и не выполняет операции записи.

## Структура решения

```text
PathPilot.sln
  src/PathPilot.Core
    Models/FileEntry.cs
    Services/IFileSystemService.cs
    Services/FileSystemService.cs
  src/PathPilot
    MainWindow.xaml
    MainWindow.xaml.cs
    ViewModels/
    Infrastructure/RelayCommand.cs
    Converters/
    Themes/
  tests/PathPilot.Core.Tests
    FileSystemServiceTests.cs
  docs/
```

### Core

`PathPilot.Core` таргетирует `net8.0`. Он содержит модель `FileEntry`, контракты файлового и operation сервисов, а также реализации `FileSystemService`, `FileOperationService` и `SettingsService`. Core не зависит от WPF и может использоваться в будущей shell-обвязке.

### Desktop shell

`PathPilot` таргетирует `net8.0-windows` с `UseWPF=true`. `MainWindow` отвечает за composition root, тему и системные сочетания клавиш. `MainViewModel` управляет вкладками, историей навигации, поиском по загруженному каталогу, состояниями загрузки и панелью сведений.

## Windows API и системные границы

MVP использует безопасные API .NET, которые обращаются к файловой системе через Windows runtime.

- `Environment.GetFolderPath` получает стандартные места пользователя.
- `Directory.EnumerateFileSystemEntries` перечисляет элементы текущего каталога.
- `File.GetAttributes`, `FileInfo.Length` и `File.GetLastWriteTimeUtc` читают метаданные.
- `Directory.GetParent` строит переход на уровень выше.
- WPF `Window`, `ListView`, `TextBox` и `ICommand` предоставляют native desktop UI.

Приложение запускается с `requestedExecutionLevel=asInvoker`. Повышение прав не запрашивается. В приложении отсутствуют вызовы shell-команд, запуск внешних приложений, изменения ACL и операции с реестром.

## Основные модули

### FileSystemService

Сервис получает абсолютный путь и возвращает список `FileEntry`. Папки сортируются перед файлами, затем элементы сортируются по имени с учётом текущей культуры. Ошибка чтения одного элемента не скрывает остальные элементы, если Windows вернула доступ к самому каталогу.

### TabState

Каждая вкладка хранит текущий путь, коллекцию загруженных элементов, стеки `BackStack` и `ForwardStack`, а также сообщения загрузки и ошибки. История изменяется только после успешной проверки существования каталога.

### MainViewModel

ViewModel связывает команды интерфейса с сервисом. Он поддерживает:

- открытие папок в активной вкладке;
- несколько вкладок и закрытие вкладок;
- переходы назад, вперёд и на уровень выше;
- поиск по имени среди элементов текущего каталога;
- light и dark theme;
- инспектор выбранного элемента;
- loading, empty и error states.

### Themes

`Light.xaml` и `Dark.xaml` содержат цветовые токены. `Controls.xaml` задаёт стили кнопок, списков, полей поиска и табов. Тема меняется заменой первой merged resource dictionary, остальные стили продолжают использовать `DynamicResource`.

### FileOperationService

`FileOperationService` разделяет preview и execute. Preview не изменяет диск и содержит источники, назначение, summary, destructive flag и наличие backup. Execute получает только подтверждённый preview.

- Create folder и rename регистрируют обратное действие.
- Copy и move регистрируют удаление или обратное перемещение.
- Delete копирует исходные объекты в `%LocalAppData%\Tesselware\PathPilot\Backups`, затем удаляет их.
- Undo использует token последней операции и обновляет активный каталог.

UI вызывает сервис через `MainViewModel.ExecuteOperationAsync`, поэтому подтверждение и обновление состояния остаются едиными для кнопок и горячих клавиш.

## План данных

В MVP данные живут в памяти процесса.

```text
Workspace
  id
  title
  tabs[]

Tab
  id
  path
  backStack[]
  forwardStack[]

FileEntry
  name
  fullPath
  isDirectory
  size
  lastWriteTimeUtc
  isHidden
  extension
```

Следующим слоем можно добавить `IWorkspaceStore` с JSON-представлением в `%LocalAppData%\Tesselware\PathPilot`. Запись состояния должна происходить только по явной команде приложения и не должна смешиваться с файловыми командами пользователя.

Версия 0.2.0 уже использует `SettingsService` и атомарную запись через временный JSON-файл. В settings хранятся theme, compact mode, hidden files, recent paths, favorites и workspace metadata.

## Будущая замена файлового адаптера

Контракт `IFileSystemService` оставляет два варианта развития.

1. Tauri или WinUI shell может предоставить отдельную реализацию через Windows API.
2. Упрощённый mock adapter может использоваться в UI-тестах без доступа к диску.

Расширенные операции записи, корзина, сетевые источники и архивы должны добавляться отдельными командами с явным security review. Базовые write-команды уже изолированы в `FileOperationService`.

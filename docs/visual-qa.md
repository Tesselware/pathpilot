# Visual QA PathPilot 0.2.0

Проверка выполнена на Windows с release-бинарником `src/PathPilot/bin/Release/net8.0-windows/PathPilot.exe`. Все действия выполнялись в локальном read-only режиме.

## Проверенные состояния

| Сценарий | Результат | Наблюдение |
| --- | --- | --- |
| Чистый запуск | PASS | Окно открылось с заголовком `PathPilot 0.2.0 · Tesselware Labs`, домашняя папка загрузилась в список. |
| Light theme | PASS | Светлые поверхности, синий акцент, читаемый текст и видимый focus state отображаются в AX-дереве окна. |
| Dark theme | PASS | Запуск `PathPilot.exe --dark` переключает кнопку на `Светлая тема` и glyph `☼`, что подтверждает выбранную dark theme. |
| Навигация в папку | PASS | Двойной клик по каталогу обновляет вкладку и breadcrumb. |
| Back navigation | PASS | Кнопка назад возвращает предыдущий каталог и активирует history state. |
| Search | PASS | Фильтр по имени обновляет количество результатов в status chip. |
| Empty state | PASS | Поиск `__pathpilot_no_match__` показывает `0 результатов` и карточку `Здесь пока пусто`. |
| Tabs | PASS | `Ctrl+T` создаёт вторую вкладку. `Ctrl+W` возвращает одну вкладку. |
| Help window | PASS | Кнопка `?` открывает модальное окно со списком сочетаний и read-only режимом. |
| Workspace control | PASS | ComboBox и боковой элемент рабочего пространства присутствуют в AX-дереве и связаны с `SelectWorkspaceCommand`. |
| Loading and error states | CODE REVIEW | XAML содержит loading overlay, error card и `Повторить`. Вручную отказ в доступе не воспроизводился на текущем профиле, unit-тесты сервиса покрывают missing directory. |
| Portable ZIP launch | PASS | ZIP распакован во временную папку, `PathPilot.exe` запустился с заголовком 0.2.0, после smoke-check процесс закрыт. |
| Settings window | PASS | Настройки открывают профиль, theme selector, compact mode, hidden files и write-flow policy. |
| Write toolbar | PASS | AX-дерево содержит `Папка`, `Переименовать`, `Удалить` и disabled `Undo` без выбранной операции. |
| Settings persistence | CODE REVIEW | `SettingsService` сохраняет theme, compact mode, hidden files, recent paths, favorites и tabs в атомарный JSON. |
| Onboarding | CODE REVIEW | Первый запуск показывает welcome window и сохраняет `HasCompletedOnboarding`. |
| Installer EXE | PASS | IExpress создал `release/installer/PathPilot-0.2.0-win-x64-setup.exe` размером 303104 байта. |

## Клавиатурные проверки

- `Ctrl+T` проверен на живом окне, в AX-дереве появились две вкладки.
- `Ctrl+W` проверен после создания второй вкладки, осталась одна вкладка.
- `Ctrl+L`, `Alt+Left`, `Alt+Right`, `F5` реализованы в `Window_PreviewKeyDown` и перечислены в справке.
- `Enter` для открытия выбранной папки реализован в обработчике `FileList_KeyDown`.

## Размеры и DPI

Системный DPI получен read-only через `user32.GetDpiForSystem`.

```text
SystemDpi=96
ScalePercent=100
Resolution=1920x1080
```

При 100% окно проверено визуально и через accessibility tree. Системное переключение на 125% и 200% не выполнялось, поскольку оно меняет настройки хоста и влияет на другие открытые приложения. В качестве безопасного smoke-check использованы `MinWidth=1100`, `MinHeight=700`, compact list layout, horizontal tab scroll и проверка длинных путей через `TextTrimming`. Полный визуальный проход на 125% и 200% остаётся внешним QA-пунктом для Windows runner или отдельного монитора с таким DPI.

## Найденные исправления

1. Удалён пустой button `•••`, который не имел команды.
2. Кнопка `?` получила рабочее окно справки.
3. Элемент рабочего пространства получил `SelectWorkspaceCommand`.
4. Добавлена версия `0.2.0` в title, status bar и справку.
5. Проверочный `ListView` сохраняет колонки в release UI и не показывает `FileEntry.ToString()`.
6. Release запуск после проверки закрывается без оставленного процесса.
7. Версия поднята до 0.2.0, добавлены operation service и settings persistence.
8. Добавлены multi-select, clipboard hotkeys и onboarding.

## Ограничения проверки

Computer Use иногда выводит screenshot другого активного окна, хотя AX state привязан к PathPilot. Поэтому визуальные выводы опираются на AX state, живое окно PathPilot и ручную проверку состояний. Системный DPI не изменялся.


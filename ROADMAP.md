# Roadmap PathPilot

## Готово в 0.2.0

- WPF shell на .NET 8;
- Fluent light/dark theme;
- локальный каталог с подтверждёнными write-операциями;
- вкладки и история навигации;
- поиск по текущей папке;
- инспектор выбранного элемента;
- loading, empty и error states;
- базовые unit-тесты;
- CI-заготовка для Windows runner;
- backup/undo operation history;
- persistence настроек и recent/favorite paths;
- архитектурная, UX/UI и threat-model документация.

## Следующий этап

1. Вынести строки в `ru-RU` и `en-US` resource bundles.
2. Добавить multi-select, clipboard copy/cut/paste и conflict resolution.
3. Добавить `Мой компьютер` с дисками и безопасной обработкой UNC путей.
4. Добавить preview для текстовых файлов и изображений без запуска shell.
5. Реализовать virtualized list и отмену загрузки отдельно для каждой вкладки.

## После review безопасности

- корзина и расширенные операции записи;
- контекстное меню с multi-select copy/move/delete;
- сетевые источники;
- архивы;
- Tauri или Windows App SDK shell;
- синхронизация рабочих пространств.

Каждая write-функция должна получить отдельную спецификацию разрешений, подтверждение пользователя и тесты восстановления.

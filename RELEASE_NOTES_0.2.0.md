# PathPilot 0.2.0

## Что изменилось

- Добавлены операции создания папки, rename и удаления через preview и confirmation dialog.
- Удаление делает backup в `%LocalAppData%\Tesselware\PathPilot\Backups`.
- Добавлен undo последней операции для create, rename, copy, move и delete.
- Добавлены настройки профиля, темы, compact mode и показа скрытых элементов.
- Состояние темы, recent paths и favorites сохраняется локально в `settings.json`.
- В боковой панели появились избранные и недавние места.
- Добавлены новые тесты для операций и persistence.
- Добавлен первый запуск с onboarding window.
- Добавлен multi-select и PathPilot clipboard для Ctrl+C/Ctrl+X/Ctrl+V.
- Добавлен глобальный error log в `%LocalAppData%\Tesselware\PathPilot\errors.log`.
- Portable и installer scripts обновлены для версии 0.2.0.

## Безопасность

Каждая write-операция сначала показывает preview. Деструктивное удаление создаёт резервную копию до изменения исходного пути. Приложение не запрашивает elevation и не выполняет shell-команды.

## Ограничения

- Вкладка поддерживает одиночное выделение. Multi-select и clipboard flow запланированы следующим этапом.
- Backup удалённых объектов хранится локально до очистки пользователем.
- Inno Setup compiler не входит в текущую среду. Fallback installer EXE собирается встроенным IExpress.

# Побег от Сахура

Трёхмерная игра от первого лица для Android и браузера. Два пути побега из пансионата, пять режимов сложности и два охотника.

Проект использует Unity **6000.7.1f1**, URP и Input System. Идентификатор Android — `ru.plumsoftware.sahur`. Экран горизонтальный.

## Подготовка

1. Скачайте проект с Git LFS, чтобы получить звуковые файлы.

   ```sh
   git clone https://github.com/plumsoftware/escape-from-sahur.git
   cd escape-from-sahur
   git lfs pull
   ```

2. Откройте папку проекта через Unity Hub в Unity 6000.7.1f1. Для Android нужны модули Android Build Support, SDK, NDK и OpenJDK.
3. Дождитесь импорта ресурсов и пакетов. Первый импорт требует интернет для зависимостей рекламы.
4. В Unity выберите **Escape From Sahur → Configure Android Java**, затем **Assets → External Dependency Manager → Android Resolver → Resolve**. Дождитесь успешного завершения.

## Запуск в редакторе

Откройте сцену `Assets/EscapeFromSahur/Generated/Scenes/Boot.unity` и нажмите **Play**.

Для отдельного просмотра обновлённого меню откройте `Assets/EscapeFromSahur/Generated/Scenes/Frontend.unity`. Перегенерация дома не нужна. [Структура меню и графические ресурсы](Docs/MenuRedesign.md).

Сцены уже включены в репозиторий. Если они отсутствуют, выполните **Escape From Sahur → Build Prototype**. Если редактор попросит сохранить Untitled, сохраните её как `Assets/Scenes/Workspace.unity`. Генератор сохраняет существующие сцены без перезаписи.

## Запуск на Android

1. Включите на телефоне отладку по USB, подключите его и подтвердите разрешение отладки.
2. Откройте **File → Build Profiles → Android**. Профиль должен быть активным.
3. В **Scene List** проверьте, что Boot включена и стоит первой.
4. В **Run Device** нажмите **Refresh** и выберите телефон.
5. Включите **Development Build**. **Export Project** и **Build App Bundle** оставьте выключенными.
6. Нажмите **Build And Run** и сохраните APK, например в `Builds/Android/Sahur.apk`.

После успешной сборки Unity установит игру на телефон. Для первого запуска запекание света можно пропустить. Если Resolve, генератор или сборка сообщают об ошибке, сначала исправьте её в Console.

В Android Development Build используется тестовая реклама Яндекса. В Editor реклама пропускается.

## Управление

WASD — движение, мышь — обзор, Shift — бег, C — приседание, E — действие, F — фонарь, B — батарейка, 1–3 — слоты, G — сброс или бросок, Tab — журнал, H — подсказка, Esc — пауза. Припасы из магазина используют Q, M и R.

На телефоне движение находится слева, обзор справа, действия вынесены на экран.

## Документация и состояние

[Прогресс и прохождение](Docs/Progress.md) · [Происхождение ресурсов](Docs/Resources.md) · [Техническое задание](EscapeFromSahur/README.md)

Сцены и ресурсы сгенерированы в Unity. Успешная Android-сборка и прохождение на устройстве пока не подтверждены.

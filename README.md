# Побег от Сахура

Игра от первого лица для Android и браузера. Исследуйте дом и двор, ищите предметы и прячьтесь от Сахура.

[Карта кода](Docs/DEVELOPER_GUIDE.md) · [Обновление ресурсов и игры](Docs/UPDATE_GUIDE.md) · [Сборки для магазинов](Docs/AndroidStoreBuilds.md)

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
4. В Unity выберите **Escape From Sahur → Configure Android Java**. Дождитесь обработки зависимостей. Настройки Android Resolver находятся в **Edit → Project Settings → External Dependency Manager → Android Resolver**. Для EDM 2.2.0 нужен Custom Main Gradle Template. При необходимости резолвер включит его автоматически.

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

WASD – движение, мышь – обзор, C – приседание, E – действие, F – фонарь, G – бросок, Tab – памятка, H – подсказка, Esc – пауза. Для выбранных расходников используйте 1 (будильник) и 2 (шокер).

На телефоне двигайтесь слева, а справа ведите пальцем для обзора. Потяните джойстик за кольцо, чтобы побежать. Верните палец внутрь для ходьбы. В режиме для левшей стороны меняются местами.

## Документация и состояние

[Прогресс и прохождение](Docs/Progress.md) · [Происхождение ресурсов](Docs/Resources.md) · [Техническое задание](EscapeFromSahur/README.md)

Сцены и ресурсы сгенерированы в Unity. Успешная Android-сборка и прохождение на устройстве пока не подтверждены.


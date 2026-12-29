# Android для трёх магазинов

В Unity откройте **File → Build Profiles**. Выберите профиль из таблицы, нажмите **Switch Profile** и дождитесь перекомпиляции. Затем выберите **Escape From Sahur → Android → Build active store profile**. Команда сохраняет результат в `Builds/Android/<магазин>/<тип>/Sahur-<магазин>-<тип>.<расширение>`. Повторная сборка того же профиля использует тот же путь.

| Профиль | Файл | Межстраничная реклама |
|---|---|---|
| Android RuStore Debug | APK | Демо |
| Android RuStore Release | APK | R-M-20703641-1 |
| Android GooglePlay Debug | APK | Демо |
| Android GooglePlay Release | AAB | Запросы отключены |
| Android AppGallery Debug | APK | Демо |
| Android AppGallery Release | APK | R-M-20766120-1 |

Все профили наследуют пакет `ru.plumsoftware.sahur`, список сцен и иконку `Assets/EscapeFromSahur/SahurIcon.png` из общих настроек. Установка одной версии поверх другой требует совместимой подписи. Для публикации проверьте параметры подписи и номер версии.

Магазин задаёт один символ в профиле. Не добавляйте его в глобальные Player Settings. В `Assets/EscapeFromSahur/Platform/LevelInterstitial.cs` ветка `DEVELOPMENT_BUILD` выбирает `demo-interstitial-yandex`. Для подключения рекламы в Google Play Release заполните пустой `AdUnit` в ветке `SAHUR_GOOGLEPLAY`. До этого SDK остаётся зависимостью, но запрос межстраничной рекламы пропускается. Старый Android Release сохраняет блок RuStore.

При проверке используйте Debug. После успешного показа следующий запрос возможен только спустя более десяти минут, при старте игры или переходе на пятую ночь. Сохранённая отметка времени общая для вариантов, установленных поверх друг друга с сохранением данных.

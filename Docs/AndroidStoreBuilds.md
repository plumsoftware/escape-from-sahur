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

## Медиация РСЯ во всех шести Android-профилях

Игра делает один запрос межстраничной рекламы в Яндекс. Источники выбираются в РСЯ. Установка адаптеров сама по себе не активирует сети в кабинете. В Google Play Release все четыре адаптера присутствуют, запросов до заполнения AdUnit нет. В Debug демоблок позволяет проверить сценарий показа, но не участие сетей в рабочем аукционе.

| Сеть | Пакет OpenUPM версии 8.8.0 | Версия Android-адаптера | Что подготовить в кабинете сети |
|---|---|---|---|
| VK Реклама | com.yandex.mobileads-mytarget-mediation | 5.51.2.4 | ID рекламного блока (Placement ID) |
| InMobi | com.yandex.mobileads-inmobi-mediation | 11.4.1.3 | Account ID и Placement ID |
| Liftoff | com.yandex.mobileads-vungle-mediation | 7.7.9.1 | App ID и Placement ID |
| Mintegral | com.yandex.mobileads-mintegral-mediation | 17.1.81.3 | App ID, App Key, Placement ID и Unit ID |

1. В кабинетах сетей зарегистрируйте приложение Android и создайте места типа Interstitial. Пройдите необходимую модерацию. Секреты вводите только в кабинетах.
2. По [инструкции РСЯ](https://ads.yandex.com/helpcenter/ru/monetization/yandex-mediation/setup) добавьте источники для соответствующего приложения и свяжите их с блоками RuStore и AppGallery из таблицы выше. Проверьте привязки каждого блока. Для Google Play повторите после получения собственного блока.
3. В Unity дождитесь загрузки пакетов. Выберите Android и выполните **Assets → External Dependency Manager → Android Resolver → Force Resolve**. В проекте используется OpenUPM. Повторный импорт тех же адаптеров через unitypackage приведёт к дублированию.
4. При обновлении меняйте версии в `Packages/manifest.json` вместе с SDK Яндекса. Сверьте изменения в `Packages/packages-lock.json`, `ProjectSettings/AndroidResolverDependencies.xml` и шаблонах `Assets/Plugins/Android/`. EDM берёт версии и репозитории из XML пакетов. Правки только внутри секций Android Resolver будут перегенерированы.
5. Проверьте наличие четырёх зависимостей `com.yandex.ads.mediation:mobileads-*` в графе Gradle. Для проверки конкретных источников используйте тестовые режимы сетей и диагностику медиации. Убедитесь, что отказ загрузки не мешает старту игры.

[Список поддерживаемых адаптеров Unity](https://ads.yandex.com/helpcenter/ru/dev/unity/list-network)

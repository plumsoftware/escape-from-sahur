# Firebase на Android

В Unity 6000.7.1f1 импортированы Analytics, Crashlytics и Cloud Messaging из Firebase Unity SDK 14.3.0. Конфигурация общая для Android-профилей с пакетом `ru.plumsoftware.sahur`. Источник установки в отчётах определяется по символу сборки, поэтому свойство `store` отражает выбранный профиль.

## Подготовка

1. Клиентская конфигурация `Assets/google-services.json` хранится в Git. При обновлении скачайте файл из настроек приложения Firebase и проверьте наличие Android-клиента для пакета игры. Не добавляйте в проект закрытые ключи сервисных аккаунтов.
2. При переимпорте используйте три пакета FirebaseAnalytics, FirebaseCrashlytics и FirebaseMessaging одной версии через Assets → Import Package → Custom Package. В проекте уже есть External Dependency Manager 2.2.0. Не подключайте одновременно вторую копию менеджера из пакетов.
3. Переключитесь на Android, дождитесь импорта и выполните Android Resolver → Force Resolve. Для первой загрузки зависимостей требуется сеть. Сохраните изменения шаблонов Gradle после успешного разрешения зависимостей.
4. В Firebase Console проверьте подключение Google Analytics и активацию Crashlytics для нужного Android-приложения. В проекте с несколькими приложениями фильтруйте отчёты и аудиторию уведомлений по игре.

## Где смотреть

- `Assets/EscapeFromSahur/Platform/GameTelemetry.cs` инициализирует SDK один раз при загрузке приложения, хранит до 32 ранних событий и подключает обработчики FCM. В редакторе и вне Android вызовы аналитики пропускаются.
- События `run_started`, `night_started`, `player_caught`, `run_won`, `run_lost` содержат сложность и номер ночи. `supply_bought` и `supply_used` передают supply_id (0 – будильник, 1 – ночь, 2 – шокер). Показ и ошибка загрузки рекламы отмечаются как `interstitial_shown` и `interstitial_load_failed`.
- Crashlytics получает необработанные исключения C# как фатальные. Для расшифровки нативных сбоев IL2CPP сохраняйте и загружайте символы соответствующей сборки по инструкции Firebase.
- В `Assets/Plugins/Android/AndroidManifest.xml` используется MessagingUnityPlayerActivity. Класс генерирует SDK перед сборкой с учётом GameActivity. Начиная с Android 13 игра запрашивает разрешение один раз. После отказа уведомления можно включить в настройках Android.

## Проверка на тестовом устройстве

1. Для Analytics включите `adb shell setprop debug.firebase.analytics.app ru.plumsoftware.sahur`, перезапустите игру и откройте DebugView. Начните партию и проверьте смену ночей. Завершите отладку командой `adb shell setprop debug.firebase.analytics.app .none.`.
2. Для Crashlytics используйте отдельную тестовую сборку и процедуру тестового сбоя Firebase. Запустите приложение повторно для отправки отчёта. В рабочей игре кнопки принудительного сбоя нет.
3. На устройстве с Google Play services разрешите уведомления. В Debug при регистрации появляется сообщение FCM registration received. Токен не записывается в лог. Получите его через точку останова в OnToken и отправьте тестовое уведомление из Firebase Console на это устройство. Сверните игру перед отправкой, затем нажмите на уведомление. Используйте сообщение с заголовком и текстом, а не только данными.
4. В открытой игре системный баннер не создаётся, при получении сообщения регистрируется `push_received_in_app`. На устройствах без Google Play services доставка FCM не предусмотрена. Huawei Push Kit отдельно не подключён.

[Настройка Unity](https://firebase.google.com/docs/unity/setup) · [Crashlytics](https://firebase.google.com/docs/crashlytics/unity/get-started) · [FCM](https://firebase.google.com/docs/cloud-messaging/unity/get-started)

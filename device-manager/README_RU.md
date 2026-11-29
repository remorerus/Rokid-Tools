# RE:Vision Device Manager (Preview)

Windows desktop utility for managing multiple Android ADB devices over USB and Wi-Fi.

## Features

### Уже реализовано в текущей preview-ветке
- Detect currently authorized USB and Wi-Fi ADB devices.
- Discover Wi-Fi ADB connect endpoints through ADB mDNS.
- Save multiple device profiles locally in the user's LocalAppData folder.
- Reconnect saved Wi-Fi endpoints with one click.
- Pair or re-pair with the temporary Android Wireless debugging pairing code.
- Save refreshed connect endpoint after pairing.
- Copy the application log and export a JSON diagnostic bundle.
- Встроенная рабочая область с вкладками «Экран», «Приложения», «Файлы», «Управление», «Диагностика».
- scrcpy в центральной панели с отдельной верхней плашкой для перемещения изображения внутри области.
- Установка APK через выбор файла или drag & drop; конфликт подписи распознаётся отдельно, приложение не удаляется автоматически.
- Список пользовательских приложений Android, запуск и удаление с подтверждением.
- Встроенный файловый браузер Android: просмотр папок, переход внутрь и на уровень выше, отправка и получение выбранных файлов через ADB push/pull.
- Быстрые ADB-действия Home/Back/Recents/Volume и запрос кнопки питания с подтверждением.
- Чтение системных параметров; изменение яркости с повторным чтением значения.
- Диагностический снимок и полный пакет с bugreport, logcat, getprop, dumpsys, manifest.json и ZIP.
- Dark interface.

### AIUI / Hi Rokid Cloud diagnostics
- Отдельная read-only диагностика облачных AIUI-ресурсов Hi Rokid: AssistServer package metadata, копия системного APK с SHA-256 для последующего анализа, зарегистрированные providers/services, AIX CLI/runtime, полные и отфильтрованные AIUI Logcat.
- Проверка известных AIUI ContentProvider authorities с сохранением SecurityException как ограничения доступа, а не признака отсутствия агента.
- TXT/JSON/ZIP-отчёт; локальная AIX-инвентаризация не смешивается с облачным ресурсным пакетом Hi Rokid.
- Полный пакет диагностики дополнен AssistServer/provider сведениями и AIUI-фильтром Logcat.
- Никакого обхода signature permissions, автоматической загрузки/установки облачных ресурсов или выдумывания Agent ID/версии.

## Requirements
- Windows 10/11 x64.
- Wi-Fi devices and PC must be on the same network.
- Wireless debugging must be enabled and pairing/authorization approved on the Android device.
- USB devices must have USB debugging enabled and be authorized.

## Recovery
- After a normal reboot or Wi-Fi reconnect, use Refresh and Connect.
- After factory reset, Android usually removes old ADB authorization and pairing. Open Wireless debugging, choose Pair device with pairing code, then use "Новое сопряжение / восстановить". Enter the pairing IP:port and temporary code shown on the device. The code is not stored.
- Pairing and connect ports are different. The app attempts mDNS discovery for the connect endpoint; if unavailable, it asks for that endpoint separately.
- USB devices normally reappear automatically after reconnecting the cable and approving authorization.
- The app does not factory-reset devices, change Wi-Fi settings, toggle Accessibility, or run arbitrary shell commands.
- Forgetting a profile removes only the local saved entry; it does not revoke Android-side pairing.

## Build
Build with Visual Studio 2022 and .NET 8 Desktop workload, or use dotnet publish.
The GitHub Actions workflow packages the self-contained x64 application with official Android platform-tools.

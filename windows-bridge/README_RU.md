# RE:Vision PC Bridge — preview

Фоновая служба Windows для read-only диагностики Rokid через ADB.

## Архитектура
- Служба сама опрашивает GitHub Issues API каждые 10 секунд. Входящие порты на ПК не открываются.
- Очередь команд должна находиться в отдельном ПРИВАТНОМ GitHub-репозитории. Не используйте публичный Rokid-Tools для диагностических результатов.
- Принимаются только комментарии от указанного GitHub login и только фиксированные команды.
- Произвольный PowerShell/cmd/shell не поддерживается.
- GitHub token защищается DPAPI LocalMachine.
- Команды только читают данные: ping, devices, wifi, accessibility, processes.

## Перед установкой
1. Создать отдельный private GitHub repo и issue для очереди.
2. Создать fine-grained PAT только для этого private repo: Issues Read and write, Metadata Read.
3. Подключить private repo к GitHub connector в ChatGPT.
4. Собрать ZIP из GitHub Actions и распаковать.
5. Запустить install-service.ps1 из PowerShell от администратора.

Это preview. Не устанавливать до отдельной проверки собранного артефакта и настройки приватной очереди.
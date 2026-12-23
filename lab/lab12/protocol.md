# Проверки T-010

Windows, .NET SDK 10.0.103, Node 24.11.1, Python 3.12.10. Локальная SQLite. Код на bc6973f. Команды PowerShell из копии проекта.

```powershell
$env:DOTNET_CLI_TELEMETRY_OPTOUT='1'
$t='tests/TravelItineraryPlanner.Backend.Tests'
dotnet restore $t -m:1 --source "$HOME\.nuget\packages" -p:NuGetAudit=false
dotnet build $t -c Release --no-restore -m:1
dotnet run --project $t -c Release --no-build -- --noresult --labels=All
```

Коды 0, 0, 0. Локальный кеш уже заполнен, аудит зависимостей отключён для автономного восстановления. На 68612be и 67256f0 по 64/64. При повторной сборке запущенный сервер держал DLL. После остановки стенда 0 предупреждений и 0 ошибок. Итоговый вывод без имён тестовых аккаунтов

```text
  Overall result: Passed
  Test Count: 64, Passed: 64, Failed: 0, Warnings: 0, Inconclusive: 0, Skipped: 0
  Start time: 2026-12-23 14:47:30Z
    End time: 2026-12-23 14:47:40Z
    Duration: 9.886 seconds

```

## Два браузерных теста

Порядок запуска и порты в [testing.md](../../docs/testing.md). Открыть адрес в браузере, пока работает Node. Для сверки манифестов брать байты из Git с LF. Временная папка методики M содержит checks и scripts, рядом копия p12. Из M выполнил следующие команды (python указывает на локальный 3.12).

```powershell
$w='projects/travel/tasks/T-010'
$b='68612be3f300e6eeeb9c4f1834f78a89cf116b79'
$env:PYTHONUTF8='1'
python checks/scan_secrets.py ../p12 --history
python checks/run.py start $w
python checks/run.py holes $w
python checks/scan_secrets.py $w --repo ../p12 --base $b --history
python checks/run.py next $w --stage init --repo ../p12 --base $b --attempt 3 --skip-check storage_init --approved-by Bowqua --approved-at 2026-12-23 --skip-reason "Только локальная работа без закрытого сервера и публикации"
$env:CITY_PORT=18012
python scripts/check_test_tree.py snapshot "$w/tests" "$w/test-manifest.json"
python checks/test_runner.py --repo ../p12 --base $b --tests "$w/tests" --command "node acceptance_tests/city.cjs" --out "$w/evidence.json"
python checks/run.py next $w --stage after-a --repo ../p12 --base $b
python checks/run.py next $w --stage after-e --repo ../p12 --base $b
$env:CITY_PORT=18013
$old=git -C ../p12 rev-parse 67256f0
python scripts/check_test_tree.py snapshot "$w/network" "$w/network-manifest.json"
python checks/test_runner.py --repo ../p12 --base $old --tests "$w/network" --command "node acceptance_tests/network.cjs" --out "$w/network.json"
```

start и holes вернули 0. Оба snapshot вернули 0. В tests только city.cjs, в network только network.cjs. Первый запуск фонового Chrome завершился 2147483651 ещё до страницы. Его исключил. После добавления ручного запуска получены два содержательных падения с кодом 1. Повторил те же команды test_runner для SHA bc6973f с отдельными выходными файлами и соответствующими портами. Оба кода 0. Скрипт всегда кладёт результат в red, поэтому успешные записи перенёс в after без изменения содержимого. См. [основной тест](evidence.json) и [обрыв](network.json).

after-e повторял с --attempt 2 и 3 на следующих двух коммитах. До package записал [ревью](review.md) и результаты по T-1..3.

```powershell
python checks/run.py record-step $w J (Resolve-Path "$w/review.md").Path --repo ../p12 --base $b
python checks/run.py next $w --stage package --repo ../p12 --base $b
python checks/run.py merge-gate $w --repo ../p12 --base $b
```

Все три кода 0 на bc6973f. [Хронология и причины исключений](gates.json), [проверки](checks.json). Сохранил [шаги до package](steps-review.json) с относительным путём к ревью, поскольку [после package](steps.json) оркестратор заменил ссылки на один протокол. Это снимки прогонов. Для повторного запуска оркестратора нужна его локальная рабочая папка с настройками, в поставку она не входит.

## Приложение

В тестовой копии wwwroot разместил tests/browser.html. Перед обработчиком кнопки подключил [browser.js](browser.js). После await test() выполнил с await выражение из tests/preview-return.js, вставив await checkOfflineList() перед переходом к list. Затем await checkCities(). Запуск собранного TravelItineraryPlanner.Web.dll с --urls https://127.0.0.1:7165 в Development, LocalKeys=true, временной базой и сертификатом. Проверка во встроенном Chromium.

- Регистрация, вход, параметры, карта, редактор, сохранение, превью, возврат, отмена и открытие прошли. Обрыв при переходе из редактора после исправления оставил изменённый порядок.
- НФТ-4. Время от клика до появления десятой карточки с учётом опроса DOM раз в 30 мс. Ряд в мс: 33 33 36 33 33 36 33 32 36 65 33 35 34 33 35 32 33 32 33 32. Девятнадцатое значение после сортировки 36 мс при пороге 2000.
- НФТ-5 и 10. На 360, 390, 768, 1366, 1920 px нет горизонтальной прокрутки, поле и сброс не меньше 44×44. Клавишей End выбран Петербург, осталась одна карточка. Tab и Enter вернули десять. Для Екатеринбурга девять, при сбросе восстановилось превью. Новых запросов нет.
- НФТ-6 частично. Отдельный стабильный Chrome и физический телефон не проверены. НФТ-9 проверен по HTTPS стенда и настройке Kestrel TLS 1.2/1.3. Захват трафика и отдельный перебор версий TLS не выполнял. Проверка принадлежности маршрутов входит в 64 теста.

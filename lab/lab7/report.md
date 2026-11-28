# Отчёт по ДЗ 7 Travel Itinerary Planner

## 1. Выбор фичи

Для этой работы я выбрал ФТ-6 из блока B2. Когда в настройках маршрута указано дробное число дней, число вне диапазона от 1 до 14 или отсутствуют выбранные категории, форма должна показать ошибку у нужного поля. С такими настройками генерацию запускать нельзя.

Проверку можно сделать отдельным компонентом. Например, если передать 3 дня и категории `museum` и `park`, получим пустой список ошибок. Если передать 0 дней и пустой список категорий, получим две ошибки. Будущий обработчик сможет показать обе сразу и не запускать генерацию.

На этом этапе проверяется именно решение валидатора. Подключение к форме и обработчику генерации, выбор города, проверка категорий по каталогу, способ передвижения, время начала, сохранение и деплой в эту работу не входят.

## 2. Что проверил перед реализацией

За основу взял локальный `main` на `be53df3`. В нём уже был слит PR №18 с ДЗ 6, а в репозитории лежали `docs/spec.md`, `docs/design.md` и `AGENTS.md`. Файла `docs/architecture.md` в корне документации не оказалось. В `lab/lab6/obrazcy/` лежал образец для другого сервиса, поэтому подготовил с Codex описание архитектуры для своего компонента.

| Что проверял | Какое решение зафиксировал до кода |
|---|---|
| ФТ-6 требует поймать дробь. Если преобразовать ввод в целое раньше проверки, можно потерять дробную часть. | Валидатор принимает `decimal`. В тестах есть `1.5` и число, отличающееся от 1 на последнем знаке. |
| В Э-2 для дней и категорий указаны разные тексты. | Возвращаем отдельный код для каждого поля. Если неверны оба, возвращаем оба кода в порядке полей. Городу и остальным настройкам соответствуют другие ФТ. |
| Для проверки достаточно уже выбранных категорий. | Передаём коллекцию идентификаторов. При отсутствии выбора она пустая. Проверку содержимого по каталогу пока не подключаем. |
| Для вычисления достаточно двух аргументов. | В `api.md` описан внутренний вызов, в `data-model.md` перечислены типы, а в архитектуре показано, как данные проходят через компонент. |
| Без рабочего запуска тестов нельзя отличить отсутствие логики от сбоя среды. | Сначала T-000 с восстановлением пакетов и запуском тестового проекта, затем T-001 с красным и зелёным этапами. |

В ДЗ 6 я уже рассматривал C#, поэтому для этого компонента остановился на C# и .NET 10, а для тестов выбрал NUnit. Пока этим выбором определён стек одной библиотеки. ADR отложил до решений, которые затронут весь сервис, например выбора формата обмена или хранилища.

С Codex разобрал, что из ФТ-6 можно проверить отдельно. Агент предложил принимать число дней как `decimal` и возвращать список кодов ошибок. Я остановился на этом варианте, потому что дробное значение должно дойти до проверки целиком, а по списку можно сразу понять, какие поля исправить. Перед реализацией поручил Codex сверить эти решения с ФТ-6 и состояниями Э-2, затем закрепить их в контракте и тестовых данных.

## 3. Задания и порядок работы

Для структуры, тестов и самого валидатора я использовал одну сессию Codex. Разделил работу на T-000 и T-001, чтобы сначала проверить запуск тестового проекта, потом получить ожидаемое падение и только после этого переходить к реализации.

| Этап | Инструкция |
|---|---|
| T-000 | «Создать библиотеку C# для .NET 10 и проект NUnit по `architecture.md`. Связать проекты и записать команды запуска в `AGENTS.md`. Проверить восстановление зависимостей и запуск тестового проекта». |
| T-001, тесты | «Добавить проверки из `testing.md`. Для компиляции ввести сигнатуру валидатора и временное тело с `NotImplementedException`. Запустить тесты, сохранить вывод и сделать отдельный коммит». |
| T-001, реализация | «Реализовать ФТ-6 по `api.md` и `data-model.md`. Проверять оба поля и вернуть ошибки в заданном порядке. Выполнить ту же команду с теми же ожиданиями». |

| Коммит | Что было готово |
|---|---|
| `2094fc2` | Архитектура, контракт, тестовые данные и задания. |
| `35c4695` | Сборка библиотеки и запуск NUnitLite. |
| `35cc063` | Девять тестов и временный метод, который бросает исключение. |
| `01f6ed5` | Рабочая реализация. Между этим коммитом и красным этапом в тестах нет изменений. |

## 4. Сбои и исправления

1. При чтении репозитория через подключение к GitHub Codex получил 404. Сетевой Git тоже не смог разрешить адрес. Поэтому продолжил работу с локальной копией на том же коммите, что и локальный `origin/main`. Состояние удалённой ветки на момент работы подтвердить не удалось.
2. На T-000 Codex сначала запустил `dotnet test`. Проекты собрались, но VSTest через 90 секунд завершился с ошибкой соединения с `testhost`. Тогда перешли на NUnitLite, который запускает тесты в процессе тестового проекта. На T-000 он запустился и сообщил `No test fixtures were found`. Это ожидаемо, потому что сами тесты появляются только в T-001.
3. NuGet не смог получить данные для проверки уязвимостей и выдал `NU1900`. Пакеты восстановились из локального кэша. Предупреждение я оставил в выводе, сборка и тесты завершились.

## 5. Красный запуск

Команды выполняем из корня репозитория.

```sh
dotnet restore tests/TravelItineraryPlanner.Backend.Tests
dotnet run --project tests/TravelItineraryPlanner.Backend.Tests -c Release --no-restore -- --noresult --labels=All
```

- `--no-restore` использует пакеты, восстановленные первой командой.
- Всё после отдельного `--` получает NUnitLite. `--noresult` отключает запись XML, а `--labels=All` выводит имя каждого запущенного случая.

Все девять проверок запустились и дошли до `Validate`. В каждой получили `NotImplementedException` из тела этого метода. Значит, тесты нашлись и были вызваны, а падение произошло там, где ещё отсутствовала реализация.

В выводах ниже путь до корня рабочей копии заменён на `.`. Красный запуск завершился с кодом 9.

<details>
<summary>Полный вывод красного запуска</summary>

```text
.\tests\TravelItineraryPlanner.Backend.Tests\TravelItineraryPlanner.Backend.Tests.csproj : warning NU1900: Error occurred while getting package vulnerability data: Unable to load the service index for source https://api.nuget.org/v3/index.json.
NUnitLite 4.2.2 (Release)
Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

Runtime Environment
   OS Version: Microsoft Windows 10.0.26200
  CLR Version: 10.0.3

Test Files
    .\tests\TravelItineraryPlanner.Backend.Tests\bin\Release\net10.0\TravelItineraryPlanner.Backend.Tests.dll

Test Discovery
  Start time: 2026-11-28 06:16:31Z
    End time: 2026-11-28 06:16:31Z
    Duration: 0.033 seconds

=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.AcceptsBoundaryDayCount(1)
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.AcceptsBoundaryDayCount(14)
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.AcceptsThreeDaysWithTwoCategories
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsEmptyCategories
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(0m)
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(15m)
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(1.5m)
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(1.0000000000000000000000000001m)
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.ReportsBothErrorsInFieldOrder

Errors, Failures and Warnings

1) Error : TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.AcceptsBoundaryDayCount(1)
System.NotImplementedException : The method or operation is not implemented.
   at TravelItineraryPlanner.Backend.RouteSettings.RouteSettingsValidator.Validate(Decimal dayCount, IReadOnlyCollection`1 categoryIds) in .\src\TravelItineraryPlanner.Backend\RouteSettings\RouteSettingsValidator.cs:line 9
   at TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.AcceptsBoundaryDayCount(Int32 dayCount) in .\tests\TravelItineraryPlanner.Backend.Tests\RouteSettingsValidatorTests.cs:line 23
   at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
   at System.Reflection.MethodBaseInvoker.InvokeDirectByRefWithFewArgs(Object obj, Span`1 copyOfArgs, BindingFlags invokeAttr)

2) Error : TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.AcceptsBoundaryDayCount(14)
System.NotImplementedException : The method or operation is not implemented.
   at TravelItineraryPlanner.Backend.RouteSettings.RouteSettingsValidator.Validate(Decimal dayCount, IReadOnlyCollection`1 categoryIds) in .\src\TravelItineraryPlanner.Backend\RouteSettings\RouteSettingsValidator.cs:line 9
   at TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.AcceptsBoundaryDayCount(Int32 dayCount) in .\tests\TravelItineraryPlanner.Backend.Tests\RouteSettingsValidatorTests.cs:line 23
   at InvokeStub_RouteSettingsValidatorTests.AcceptsBoundaryDayCount(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithOneArg(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)

3) Error : TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.AcceptsThreeDaysWithTwoCategories
System.NotImplementedException : The method or operation is not implemented.
   at TravelItineraryPlanner.Backend.RouteSettings.RouteSettingsValidator.Validate(Decimal dayCount, IReadOnlyCollection`1 categoryIds) in .\src\TravelItineraryPlanner.Backend\RouteSettings\RouteSettingsValidator.cs:line 9
   at TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.AcceptsThreeDaysWithTwoCategories() in .\tests\TravelItineraryPlanner.Backend.Tests\RouteSettingsValidatorTests.cs:line 14
   at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
   at System.Reflection.MethodBaseInvoker.InvokeWithNoArgs(Object obj, BindingFlags invokeAttr)

4) Error : TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsEmptyCategories
System.NotImplementedException : The method or operation is not implemented.
   at TravelItineraryPlanner.Backend.RouteSettings.RouteSettingsValidator.Validate(Decimal dayCount, IReadOnlyCollection`1 categoryIds) in .\src\TravelItineraryPlanner.Backend\RouteSettings\RouteSettingsValidator.cs:line 9
   at TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsEmptyCategories() in .\tests\TravelItineraryPlanner.Backend.Tests\RouteSettingsValidatorTests.cs:line 39
   at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
   at System.Reflection.MethodBaseInvoker.InvokeWithNoArgs(Object obj, BindingFlags invokeAttr)

5) Error : TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(0m)
System.NotImplementedException : The method or operation is not implemented.
   at TravelItineraryPlanner.Backend.RouteSettings.RouteSettingsValidator.Validate(Decimal dayCount, IReadOnlyCollection`1 categoryIds) in .\src\TravelItineraryPlanner.Backend\RouteSettings\RouteSettingsValidator.cs:line 9
   at TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(Decimal dayCount) in .\tests\TravelItineraryPlanner.Backend.Tests\RouteSettingsValidatorTests.cs:line 31
   at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
   at System.Reflection.MethodBaseInvoker.InvokeDirectByRefWithFewArgs(Object obj, Span`1 copyOfArgs, BindingFlags invokeAttr)

6) Error : TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(15m)
System.NotImplementedException : The method or operation is not implemented.
   at TravelItineraryPlanner.Backend.RouteSettings.RouteSettingsValidator.Validate(Decimal dayCount, IReadOnlyCollection`1 categoryIds) in .\src\TravelItineraryPlanner.Backend\RouteSettings\RouteSettingsValidator.cs:line 9
   at TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(Decimal dayCount) in .\tests\TravelItineraryPlanner.Backend.Tests\RouteSettingsValidatorTests.cs:line 31
   at InvokeStub_RouteSettingsValidatorTests.RejectsInvalidDayCount(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithOneArg(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)

7) Error : TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(1.5m)
System.NotImplementedException : The method or operation is not implemented.
   at TravelItineraryPlanner.Backend.RouteSettings.RouteSettingsValidator.Validate(Decimal dayCount, IReadOnlyCollection`1 categoryIds) in .\src\TravelItineraryPlanner.Backend\RouteSettings\RouteSettingsValidator.cs:line 9
   at TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(Decimal dayCount) in .\tests\TravelItineraryPlanner.Backend.Tests\RouteSettingsValidatorTests.cs:line 31
   at InvokeStub_RouteSettingsValidatorTests.RejectsInvalidDayCount(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithOneArg(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)

8) Error : TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(1.0000000000000000000000000001m)
System.NotImplementedException : The method or operation is not implemented.
   at TravelItineraryPlanner.Backend.RouteSettings.RouteSettingsValidator.Validate(Decimal dayCount, IReadOnlyCollection`1 categoryIds) in .\src\TravelItineraryPlanner.Backend\RouteSettings\RouteSettingsValidator.cs:line 9
   at TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(Decimal dayCount) in .\tests\TravelItineraryPlanner.Backend.Tests\RouteSettingsValidatorTests.cs:line 31
   at InvokeStub_RouteSettingsValidatorTests.RejectsInvalidDayCount(Object, Span`1)
   at System.Reflection.MethodBaseInvoker.InvokeWithOneArg(Object obj, BindingFlags invokeAttr, Binder binder, Object[] parameters, CultureInfo culture)

9) Error : TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.ReportsBothErrorsInFieldOrder
System.NotImplementedException : The method or operation is not implemented.
   at TravelItineraryPlanner.Backend.RouteSettings.RouteSettingsValidator.Validate(Decimal dayCount, IReadOnlyCollection`1 categoryIds) in .\src\TravelItineraryPlanner.Backend\RouteSettings\RouteSettingsValidator.cs:line 9
   at TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.ReportsBothErrorsInFieldOrder() in .\tests\TravelItineraryPlanner.Backend.Tests\RouteSettingsValidatorTests.cs:line 47
   at System.Reflection.MethodBaseInvoker.InterpretedInvoke_Method(Object obj, IntPtr* args)
   at System.Reflection.MethodBaseInvoker.InvokeWithNoArgs(Object obj, BindingFlags invokeAttr)

Run Settings
    Number of Test Workers: 20
    Work Directory: .
    Internal Trace: Off

Test Run Summary
  Overall result: Failed
  Test Count: 9, Passed: 0, Failed: 9, Warnings: 0, Inconclusive: 0, Skipped: 0
    Failed Tests - Failures: 0, Errors: 9, Invalid: 0
  Start time: 2026-11-28 06:16:31Z
    End time: 2026-11-28 06:16:31Z
    Duration: 0.047 seconds
```

</details>

## 6. Независимое ревью

После зелёного запуска я передал документы, тесты и diff `main...lab7` в отдельную сессию Codex для проверки.

> Посмотри docs/spec.md (ФТ-6), docs/design.md (Э-2), новые docs/*.md, tasks/*.md, тесты и `git diff main...lab7`. Проверь, совпадают ли границы, ошибки и ожидания со спецификацией, ловят ли тесты реальные дефекты вместо подгонки под реализацию, и действительно ли красный коммит 35cc063 предшествует реализации 01f6ed5. Найди конкретные замечания с путём/строкой, раздели обязательные и необязательные. Отдельно проверь воспроизводимость команд из AGENTS.md. Если запускаешь тесты, сообщи команду и результат. Файлы не меняй.

1. Проверяющий сверил правила с ФТ-6 и оба сообщения с Э-2. Тексты совпали. Граница ответственности будущего обработчика описана в архитектуре и контракте.
2. По тестам проверяющий отметил, что они заметят ошибку на границе, потерю дробной части при преобразовании в `double`, пропуск проверки категорий, ранний возврат и перестановку ошибок. `35cc063` действительно прямой предок `01f6ed5`, между ними менялось только тело валидатора.
3. Проверяющий повторил восстановление пакетов и запуск из `AGENTS.md`. Прошли 9 из 9, код выхода 0. Восстановление с пустым кэшем в этом окружении не проверялось.
4. По итогам ревью поправил ссылки в архитектуре, контракте и T-001, чтобы они вели сразу к разделу Э-2. Код и тесты прошли ревью без замечаний, требующих исправления.

## 7. Повторная проверка после ревью

После правки ссылок повторил запуск той же командой. Все девять тестов прошли, код выхода 0.

```sh
dotnet run --project tests/TravelItineraryPlanner.Backend.Tests -c Release --no-restore -- --noresult --labels=All
```

<details>
<summary>Полный вывод итогового запуска</summary>

```text
.\tests\TravelItineraryPlanner.Backend.Tests\TravelItineraryPlanner.Backend.Tests.csproj : warning NU1900: Error occurred while getting package vulnerability data: Unable to load the service index for source https://api.nuget.org/v3/index.json.
NUnitLite 4.2.2 (Release)
Copyright (c) Charlie Poole, Rob Prouse and Contributors. MIT License - see LICENSE.txt

Runtime Environment
   OS Version: Microsoft Windows 10.0.26200
  CLR Version: 10.0.3

Test Files
    .\tests\TravelItineraryPlanner.Backend.Tests\bin\Release\net10.0\TravelItineraryPlanner.Backend.Tests.dll

Test Discovery
  Start time: 2026-11-28 06:18:37Z
    End time: 2026-11-28 06:18:37Z
    Duration: 0.033 seconds

=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.AcceptsBoundaryDayCount(1)
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.AcceptsBoundaryDayCount(14)
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.AcceptsThreeDaysWithTwoCategories
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsEmptyCategories
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(0m)
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(15m)
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(1.5m)
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.RejectsInvalidDayCount(1.0000000000000000000000000001m)
=> TravelItineraryPlanner.Backend.Tests.RouteSettingsValidatorTests.ReportsBothErrorsInFieldOrder

Run Settings
    Number of Test Workers: 20
    Work Directory: .
    Internal Trace: Off

Test Run Summary
  Overall result: Passed
  Test Count: 9, Passed: 9, Failed: 0, Warnings: 0, Inconclusive: 0, Skipped: 0
  Start time: 2026-11-28 06:18:37Z
    End time: 2026-11-28 06:18:37Z
    Duration: 0.015 seconds
```

</details>

## 8. Время и расход

От первой проверки файлов до оформления отчёта ушло примерно 8 минут. Codex не показывает точное число токенов, поэтому расход оценил по индикатору 5-часового лимита. До работы оставалось 100%, после работы 89%. Остаток снизился на 11 процентных пунктов.

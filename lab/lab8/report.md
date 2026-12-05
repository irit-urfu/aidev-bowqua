# Отчёт по ДЗ 8 Travel Itinerary Planner

## 1. Что было в начале

Для ДЗ 8 мне понадобились библиотека, NUnit и валидатор из ДЗ 7. В локальном `main` на `d86d164` уже было задание ДЗ 8, но его история ещё не содержала `96766a8` с ДЗ 7. Поэтому в отдельной копии `lab8` сначала подключил эту ветку локальным слиянием `0c01dec`. Так я получил актуальное задание и рабочие тесты ДЗ 7 в одной ветке.

Проверку начал примерно в 12:00 по Екатеринбургу. В этой работе использовал один Codex для документов, тестов и кода и одну отдельную модель для ревью.

## 2. Дорожная карта и выбор фичи

Сначала разложил подтверждённые требования по результатам, которые можно проверить. Например, форма настройки закрывает ФТ-6 целиком, когда действительно показывает ошибки полей и останавливает генерацию. Сам валидатор уже работает, поэтому отмечен как часть каркаса. Аналогично порядок одного дня готовится отдельно, а генератор и редактор будут вызывать этот код в своих срезах. В карте 23 обычных ФТ с одним местом реализации и 2 сквозных ФТ. Проверка доступа и запись событий появляются по ходу сценария. НФТ собрал в `testing.md`, так как их нужно проверять повторно в разных срезах.

Из ФТ-10 взял одну фичу для T-002. На входе есть достопримечательности одного дня и время переходов для выбранного способа передвижения. Нужно найти порядок с минимальной суммой и выбрать лексикографически меньшую последовательность при равенстве. Например, если самый короткий переход из B ведёт в C, из этого ещё не следует, что путь B, C, A окажется быстрее B, A, C. Для пяти точек достаточно перебрать максимум 120 последовательностей и сравнить суммы. Редактору нужна другая операция. Она сохраняет переданный порядок, потому что пользователь выбрал его вручную.

Проверка двух режимов уже воспроизводится через публичные методы. Подключение к генератору и редактору, выбор каталога и провайдера, внешний API, карта и хранение остались в следующих срезах. Вторую фичу не брал, потому что для неё пришлось бы вводить ещё одну границу и дольше проверять изменения. Стек остался тем же, матрица передаётся в памяти, поэтому новый ADR здесь не понадобился.

## 3. Как вычитал правила и поставил задачу

В `AGENTS.md` убрал длинную таблицу ролей из ДЗ 6 и описание работы параллельных разработчиков. Оставил последовательность, по которой смогу продолжить с новой сессии. Сначала карта и задание, затем нужные разделы документов, потом красный и зелёный коммиты. Команды взял из рабочего запуска ДЗ 7. Отдельно записал, кого касается защита карты, контрактов и тестов из красного коммита. В конце уточнил, чем подтверждается готовность и кто меняет статус.

| Этап | Формулировка для Codex |
|---|---|
| План и границы | «Разложи 25 подтверждённых ФТ по срезам. ФТ-3 и ФТ-27 проверяй там, где они применимы. Выдели T-002 для порядка посещений дня по готовой матрице и запиши проверки до кода». |
| Проверки | «По T-002 напиши тесты A1–A4 и проверки границ. Оставь два метода с `NotImplementedException`, запусти пробу A1, затем весь проект и зафиксируй красный коммит». |
| Реализация | «Реализуй оба вызова `DayVisitOrder` по контракту. Найди глобальный минимум с учётом направлений, недоступных переходов и равных сумм. В редакторе верни ручной порядок. Тесты и контракты не менять». |

В A1 перебрал суммы для всех шести порядков. Минимум равен 16, а лучший результат жадного выбора ближайшей точки равен 18. Поэтому случай отличает полный поиск от жадного даже при переборе стартов. В A2 вызвал генерацию и ручное упорядочивание по очереди. В A3 проверил равные суммы на идентификаторах с разным регистром, а в A4 разобрал случаи, когда доступен только один полный порядок и когда полного порядка нет.

## 4. Каркас и красный коммит

Из корня использовал .NET SDK 10.0.103 и NUnitLite 4.2.2.

```sh
dotnet restore tests/TravelItineraryPlanner.Backend.Tests
dotnet run --project tests/TravelItineraryPlanner.Backend.Tests -c Release --no-restore -- --noresult --labels=All
```

После восстановления запустились все девять тестов ДЗ 7. NuGet выпустил `NU1900`, потому что в этом окружении не загрузился индекс для проверки уязвимостей. Пакеты восстановились из кэша, поэтому оставил предупреждение в выводе и продолжил. Настройки аудита не менял.

```text
Overall result: Passed
Test Count: 9, Passed: 9, Failed: 0, Warnings: 0, Inconclusive: 0, Skipped: 0
```

Для красного этапа оставил тела методов, которые бросают `NotImplementedException`. Все 13 новых тестов дошли до заглушки. В пяти тестах вместо ожидаемого `ArgumentException` пришло исключение заглушки. Остальные восемь NUnit показал как ошибки выполнения. Все девять старых тестов остались зелёными.

```text
1) Error : TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.DayWithAtMostOneVisitNeedsNoTransitions(0)
System.NotImplementedException : The method or operation is not implemented.
   at TravelItineraryPlanner.Backend.DayPlanning.DayVisitOrder.ForGeneration(...)

Test Run Summary
  Overall result: Failed
  Test Count: 22, Passed: 9, Failed: 13, Warnings: 0, Inconclusive: 0, Skipped: 0
    Failed Tests - Failures: 5, Errors: 8, Invalid: 0
```

Путь в стеке сокращён. Код выхода красного прогона 13. Документы находятся в `661600d`, тесты и заглушка в `22c1dac`, реализация в `267d16d`. Между красным и зелёным коммитами менялся только `DayVisitOrder.cs`.

## 5. Независимое ревью

Задание, изменённые документы, тесты и diff отдал отдельной модели GPT-6.1 Sol. Она проверяла материалы в режиме чтения.

> Сверь ФТ-10 и подтверждённые ФТ и НФТ со срезами, контрактами и T-002. Сравни тесты `22c1dac` и `267d16d`. Проверь, что они ловят ошибку в результате и что между коммитами их не ослабили. Проверь достижимость путей, лексикографию и переполнение. По возможности запусти общий набор. Файлы не меняй.

| Замечание или вывод | Решение |
|---|---|
| Проверяющий подтвердил, что карта охватывает все 25 ФТ, обе сквозные проверки добавляются по ходу сценария и в стратегии отражены все 10 НФТ. | В финальной вычитке уточнил столбец полных ФТ. S0 и S1 содержат компоненты, а сами ФТ-6 и ФТ-10 имеют по одному месту полного выполнения. |
| Код соблюдает направленность, ограничения и ручной порядок. В красном и зелёном коммитах тестовый файл имеет один и тот же Git blob `c7f1304a95083c9cbc9f55ca91681e48d6a29829`. Независимый запуск дал 22 из 22, код выхода 0. | Принял результат. Тесты после красного коммита оставил в том же виде. |
| Предложено добавить случай, где даже оптимальная сумма больше `int.MaxValue`, и отдельное равенство на нулевых переходах. | Отложил. Текущий тест уже ловит переполнение, которое делает дорогой маршрут ошибочно самым дешёвым. Нулевой переход и равные суммы проверяются в двух отдельных сценариях. |
| Предложено отдельно закрепить посторонние пары матрицы и неизменность входа при генерации. | Оставил как усиление на будущее. По коду обход обращается только к парам входных ID, а сортируется копия. Приёмочные сценарии T-002 прошли. |

## 6. Итоговая проверка и приёмка

После уточнения документов ещё раз запустил общую команду. Прошли 22 из 22, код выхода 0. После проверки принял T-002 и отметил S1 как `готов`. Срезы с генератором и редактором остаются в дорожной карте.

```sh
dotnet run --project tests/TravelItineraryPlanner.Backend.Tests -c Release --no-restore -- --noresult --labels=All
```

В выводе путь до корня заменён на `.`.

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
  Start time: 2026-11-28 07:09:02Z
    End time: 2026-11-28 07:09:02Z
    Duration: 0.034 seconds

=> TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.DayWithAtMostOneVisitNeedsNoTransitions(0)
=> TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.DayWithAtMostOneVisitNeedsNoTransitions(1)
=> TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.EditorKeepsManualOrderAfterGeneration
=> TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.EqualCostsUseOrdinalOrder
=> TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.FiveVisitsUseTotalsLargerThanInt
=> TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.GenerationFindsGlobalMinimumInDirectedMatrix
=> TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.GenerationUsesOnlyReachableTransitions(True)
=> TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.GenerationUsesOnlyReachableTransitions(False)
=> TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.IncompleteMatrixIsRejected
=> TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.InvalidVisitIdsAreRejectedInBothModes("A","B","C","D","E","F")
=> TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.InvalidVisitIdsAreRejectedInBothModes("A","A")
=> TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.InvalidVisitIdsAreRejectedInBothModes("A","")
=> TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.NegativeDurationIsRejected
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
  Test Count: 22, Passed: 22, Failed: 0, Warnings: 0, Inconclusive: 0, Skipped: 0
  Start time: 2026-11-28 07:09:02Z
    End time: 2026-11-28 07:09:02Z
    Duration: 0.026 seconds
```

</details>

## 7. Время и расход

В начале остаток 5-часового лимита Codex был **89%**. Источник — показание в интерфейсе. Во время итогового замера интерфейс показал **80%**. Остаток снизился на 9 процентных пунктов и лимита хватило на работу. Счётчик лимита относится ко всему аккаунту, поэтому по нему нельзя выделить расход отдельной команды. Точные токены, нейрокредиты, стоимость, оставшееся контекстное окно и другие интервалы для этой работы получить не удалось. Для этих показателей числовую оценку не подставлял.

Пробу сделал на A1. Сначала собрал тестовый проект, потом отдельно запустил один тест с `--no-build`. Получилось T₁ = 0,754 с, включая запуск процесса. Если запускать 13 аналогичных проверок по одной, оценка T = N × T₁ = 13 × 0,754 = 9,802 с без сборки. По той же формуле расход составил бы 13 × C₁ токенов или нейрокредитов и 13 × M₁ денег. C₁ и M₁ по одному тесту инструмент не показал. Оценка серии укладывалась в оставшееся до срока время. Вместо 13 запусков выбрал один запуск всего класса, а обязательный регрессионный запуск сохранил.

```sh
dotnet build tests/TravelItineraryPlanner.Backend.Tests -c Release --no-restore
dotnet run --project tests/TravelItineraryPlanner.Backend.Tests -c Release --no-build -- --noresult --labels=All --test=TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests.GenerationFindsGlobalMinimumInDirectedMatrix
dotnet run --project tests/TravelItineraryPlanner.Backend.Tests -c Release --no-build -- --noresult --labels=All --test=TravelItineraryPlanner.Backend.Tests.DayVisitOrderTests
```

| Операция | Количество | Оценка | Факт |
|---|---:|---|---|
| Восстановление пакетов | 1 | Подготовка окружения, отдельно от серии | 6,552 с, exit 0 |
| Исходный прогон ДЗ 7 | 9 тестов | Базовая проверка до изменений | 25,063 с со сборкой, 9 прошли |
| Подготовка пробного запуска | 1 сборка | Отдельно от T₁ | 24,113 с, exit 0 |
| Проба A1 без сборки | 1 тест | Исходный замер | 0,754 с, одно ожидаемое падение |
| Серия T-002 без сборки | 13 тестов | 9,802 с при отдельных запусках | 0,671 с одним запуском, 13 ожидаемых падений |
| Полный красный прогон | 22 теста | Проверка новой фичи и регрессии | 1,141 с, 9 прошли и 13 упали |
| Первый зелёный прогон | 22 теста | Те же тесты, включая регрессию | 25,116 с со сборкой, 22 прошли |
| Итоговый прогон после ревью | 22 теста | Повтор общей команды | 1,262 с, 22 прошли |
| 5-часовой лимит Codex | 1 задача, общий счётчик аккаунта | 89% осталось перед работой, расход по отдельным операциям не виден | 80% осталось, снижение на 9 п. п. |

Время команд измерял по `Stopwatch` снаружи процесса. При пакетном запуске получилось на 9,131 с меньше прогноза, то есть примерно на 93% меньше времени для этой серии. Это сравнение с оценкой 13 отдельных запусков без сборки, а не экономия по всему ДЗ. Порог 2× от оценки равен 19,604 с. Пакетный запуск его не превысил. Сборка в это сравнение не входит.

Два отфильтрованных красных запуска заняли суммарно 1,425 с. Вместе с полным красным прогоном на ожидаемые падения ушло 2,566 с исполнения. Они показали отсутствие поведения до кода. Отдельного повтора из-за `NU1900` не потребовалось. Для экономии контекста взял один компонент с готовой матрицей, повторно использовал каркас и дал отдельной модели только материалы T-002 и карту. Сколько токенов это сэкономило, по счётчику аккаунта измерить нельзя.

От проверки основы до итогового прогона прошло около 9 минут.

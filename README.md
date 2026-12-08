# CrossApp

Наскрізний проєкт з крос-платформного програмування.

Предметна область: Склад. Сутності: Product, StockBatch, Warehouse, Movement. Призначення: облік залишків товарів по партіях.

## Структура solution

```
CrossApp/
├── CrossApp.slnx
├── README.md
├── data/
│   ├── sample.csv       # товари, CSV, 3 навмисно пошкоджені рядки
│   ├── sample.json      # ті самі товари, JSON, 3 пошкоджені записи
│   └── mixed.txt        # різнорідні рядки: P (товар) і W (склад)
└── src/
    ├── Core/            # class library, без точки входу
    │   ├── Core.csproj
    │   ├── EnvironmentInfo.cs
    │   ├── Dto/         # формат даних: ProductDto, WarehouseDto, ImportResult<T>, MixedImportResult, ImportStats
    │   ├── Abstractions/ # ICatalogStore — контракт сховища, INotificationSink — приймач сповіщень
    │   ├── Events/      # CatalogChangeKind, CatalogChangedEventArgs — дані події сервісу
    │   ├── DomainException.cs, StorageException.cs  # доменна і технічна помилки
    │   ├── Configuration/ # AppOptions, StorageOptions (ResolveFullPath)
    │   ├── Reports/     # ReportService (LINQ-звіти), DTO StockLine, GroupSummary, TopBy, Join-звіти
    │   ├── Storage/     # InMemoryCatalogStore, FileCatalogStore, CachingCatalogStore
    │   ├── Services/    # CatalogService — бізнес-операції
    │   ├── SampleData.cs # 15 записів для демо
    │   ├── Domain/      # модель з поведінкою: Product, ProductStatus, Warehouse, Movement, MovementKind, ProductImportExtensions
    │   └── Import/      # ProductCsvImporter, ProductJsonImporter, MixedCsvImporter
    ├── Api/             # Minimal API (лаба 10): Contracts, Endpoints, Validation, Api.http
    ├── Infrastructure/  # EF Core + SQLite (лаба 11): AppDbContext, ProductRow 1:N BatchRow, EfCatalogStore, Migrations/
    ├── Web/             # Blazor Web App, Interactive Server (лаба 12): Contracts/, Services/ProductsApiClient, Components/Pages/
    └── Cli/             # консольний застосунок
        ├── Cli.csproj   # ProjectReference на Core
        ├── Program.cs   # composition root: єдине місце з конкретними сховищами; маршрутизація режимів
        ├── EventsDemo.cs    # сценарій подій лабораторної 6
        ├── ReportCommand.cs # підкоманди report-* лабораторної 7
        ├── AsyncImportCommand.cs # async-імпорт, Ctrl+C, таймаут (лаба 8)
        ├── AppConfiguration.cs # збирання конфігурації (лаба 9)
        ├── DataCommands.cs # config, export (лаба 9)
        ├── appsettings.json, appsettings.Development.json, appsettings.Production.json
        ├── ChangeFormatter.cs # формат рядка журналу
        ├── Sinks/           # ConsoleSink, FileSink, CompositeSink (додаткове завдання 1 лаби 6)
        ├── StoreFactory.cs  # альтернативний вибір сховища (додаткове 3)
        ├── CatalogDemo.cs   # сценарії лабораторної 5 (працює лише з інтерфейсом і сервісом)
        ├── DomainDemo.cs    # сценарії лабораторної 4
        └── ImportCommand.cs # імпорт CSV/JSON/TXT (лабораторна 3)
```

Напрямок залежності: `Cli → Core` (односторонній, без циклів).

## Запуск

```
dotnet build
dotnet run --project src/Cli                        # сервіс + сховище в пам'яті (лаба 5)
dotnet run --project src/Cli -- --file              # сервіс + файлове сховище (лаба 5)
dotnet run --project src/Cli -- --cache             # + декоратор CachingCatalogStore
dotnet run --project src/Cli -- --file --cache --factory   # сховище збирає StoreFactory
dotnet run --project src/Cli -- report-top          # звіти LINQ (лаба 7), див. розділ нижче
dotnet run --project src/Cli -- config              # ефективні налаштування (лаба 9)
dotnet run --project src/Cli -- export              # експорт колекції в JSON (лаба 9)
dotnet run --project src/Cli -- import-json         # async-імпорт data/import.json (лаба 8)
dotnet run --project src/Cli -- --sinks             # сповіщення через INotificationSink (лаба 6, додаткове)
dotnet run --project src/Cli -- --domain            # демонстрація доменної моделі (лаба 4)
dotnet run --project src/Cli -- data/sample.csv     # імпорт CSV
dotnet run --project src/Cli -- data/sample.csv --verbose   # + Action<string> про пропущені рядки
dotnet run --project src/Cli -- data/sample.json    # JSON-імпортер
dotnet run --project src/Cli -- data/mixed.txt      # різнорідні рядки P/W
dotnet run --project src/Cli -- nonexistent.csv     # код виходу 1
```

Код виходу (режим імпорту): `0` — успіх (навіть якщо частину рядків пропущено), `1` — файл не знайдено,
`2` — непідтримуване розширення.

## Середовище

.NET SDK 10.0, Ubuntu 24.04 x64

## Публікація: self-contained vs framework-dependent

```
dotnet publish src/Cli -c Release -r linux-x64 --self-contained true -o publish/sc
dotnet publish src/Cli -c Release -r linux-x64 --self-contained false -o publish/fd
```

| RID       | Режим               | Розмір publish | Потрібен runtime |
| --------- | ------------------- | -------------- | ---------------- |
| linux-x64 | self-contained      | 80 МБ          | ні               |
| linux-x64 | framework-dependent | 144 КБ         | так (.NET 10)    |

**Framework-dependent** — публікація містить лише код застосунку та NuGet-залежності;
на машині користувача має бути встановлений сумісний .NET Runtime. Каталог малий.

**Self-contained** — до публікації додається копія .NET Runtime для конкретного RID;
застосунок працює без попередньо встановленого .NET, але каталог значно більший
і прив'язаний до конкретної платформи.

Цікавий нюанс: `RID (від .NET)`, який повертає `RuntimeInformation.RuntimeIdentifier`,
відрізняється між публікаціями одного й того ж коду — self-contained повертає
узагальнений `linux-x64` (RID, під який публікували), а framework-dependent — більш
детальний `ubuntu.24.04-x64` (визначається під час виконання з системи).

## Multi-targeting

Не виконувалось у цій роботі (опційний крок 5). Проєкт Core і Cli збираються під
`net10.0`.

## Додаткове завдання (Self-contained публікація для різних RID)

Порівняння розмірів збірок для двох платформ (.NET 10):

- `linux-x64` publish: 165.2 МБ
- `win-x64` publish: 160.8 МБ

## Формат даних (лабораторна 3)

Кодування всіх файлів — UTF-8. Роздільник — крапка з комою (`;`), задано константою `Separator`.
Порожні рядки та рядки, що починаються з `#`, ігноруються.

| Файл | Імпортер | Формат |
| ---- | -------- | ------ |
| `*.csv` | `ProductCsvImporter` | `id;sku;name;unit;quantity`; заголовок необов'язковий (пропускається, якщо перший рядок починається з `id`) |
| `*.json` | `ProductJsonImporter` | масив об'єктів `{ "id", "sku", "name", "unit", "quantity" }`; імена полів без урахування регістру; кожен запис розбирається окремо |
| `*.txt` | `MixedCsvImporter` | `P;id;sku;name;unit;quantity` — товар, `W;id;name;city` — склад; префікс лише великою літерою |

Імпортер вибирається за розширенням файлу в `Program.cs` (switch expression).
Пошкоджені рядки не зупиняють імпорт: вони потрапляють у `Errors` з номером рядка (CSV, TXT) або записа (JSON).

У `sample.csv` навмисно пошкоджені рядки 12–14, у `sample.json` — записи 11–13, у `mixed.txt` — рядки 10–13.
Це тестові дані.

Обмеження JSON: якщо властивості `quantity` у записі немає зовсім, `System.Text.Json` підставляє `0`
(помилки не буде); для `null` або нечислового значення запис відхиляється.

## Додаткові завдання лабораторної 3

1. **JSON-імпортер** на тих самих типах (`System.Text.Json`), вибір імпортера за розширенням.
2. **Різнорідні рядки за префіксом**: один `switch` повертає або товар, або склад, або помилку.
3. **Статистика імпорту** одним рядком: `Статистика: усього 13, прийнято 10, пропущено 3 (23.1% помилок)`.

## Доменна модель (лабораторна 4)

`Product` (Core/Domain) — сутність із поведінкою. `ProductDto` (Core/Dto) лишився форматом даних:
DTO переносить дані, сутність захищає правила. Зв'язок — `Product.ToDto()` і `Product.FromDto(dto)`;
`FromDto` проходить через `Create`, тобто через ті самі перевірки.

Стан інкапсульовано: конструктор приватний, створення тільки через `Product.Create`,
`Id`/`Sku`/`Name`/`Unit` доступні лише для читання, залишок змінюють тільки `RegisterArrival` і `Issue`.
Історія руху `Movements` назовні — `IReadOnlyList<Movement>` (`AsReadOnly()`).

### Інваріанти

1. Ідентифікатор не порожній — `ArgumentException` (`Create`).
2. SKU не порожній — `ArgumentException` (`Create`); значення нормалізується (`Trim`, верхній регістр).
3. Назва не порожня — `ArgumentException` (`Create`).
4. Одиниця виміру не порожня — `ArgumentException` (`Create`).
5. Початковий залишок не від'ємний — `ArgumentOutOfRangeException` (`Create`).
6. Кількість приходу більша за нуль — `ArgumentOutOfRangeException` (`RegisterArrival`).
7. Кількість видачі більша за нуль — `ArgumentOutOfRangeException` (`Issue`).
8. Видати можна не більше за залишок — `InvalidOperationException` (`Issue`).
9. `Id` і `Sku` після створення не змінюються (немає `set`).
10. Історію руху не можна змінити ззовні (`IReadOnlyList`, приведення до `List` неможливе).
11. `FromDto` не обходить перевірки: пошкоджений DTO дає виняток, а не некоректну сутність.
12. Статус товару змінюється лише допустимими переходами — `InvalidOperationException` (`ChangeStatus`).
13. Архівувати можна лише товар із нульовим залишком — `InvalidOperationException` (`Archive`).
14. Прихід можливий лише для активного товару, видача — для неархівного — `InvalidOperationException`.
15. Місткість складу більша за нуль; id і назва складу не порожні (`Warehouse.Create`).
16. Сума залишків на складі не перевищує місткість — `InvalidOperationException` (`Warehouse.AddProduct`, `Receive`).
17. SKU на складі унікальні; невідомий SKU — `InvalidOperationException` (`Warehouse`).

Перевірки виконуються до зміни стану, тому після відмови об'єкт залишається таким, як був.
Core/Domain не залежить від `Console`, `File` і Cli.

### Додаткове завдання 1

`ProductImportExtensions.ToDomain(ImportResult<ProductDto>)` повертає `ImportResult<Product>`:
сутності, що пройшли інваріанти, плюс помилки розбору файлу та доменні помилки.

### Додаткові завдання 2 і 3

**Статуси (завдання 3).** `ProductStatus`: `Active`, `Discontinued`, `Archived`. Допустимі переходи
задано таблицею правил у `switch` expression (`Product.ChangeStatus`):
`Active → Discontinued`, `Discontinued → Active`, `Discontinued → Archived` (лише при нульовому залишку).
`Archived` — кінцевий стан. Статус у DTO поки не зберігається, `FromDto` повертає `Active`.

**Правило між двома сутностями (завдання 2).** «Сума залишків усіх товарів не перевищує місткість складу»
охоплює `Warehouse` і кілька `Product`. Сам `Product` склад не знає, тому гарантувати правило не може;
його перевіряє корінь агрегату `Warehouse` (`AddProduct`, `Receive`). Обмеження: `Product.RegisterArrival`
лишається публічним, і виклик його напряму обходить перевірку місткості. Тому такі правила зазвичай виносять
у сервіс (CatalogService, тиждень 5), який працює зі сховищем і викликає операції лише через склад.

## Сервісний шар (лабораторна 5)

| Роль | Тип | Розташування |
| ---- | --- | ------------ |
| Контракт сховища | `ICatalogStore` | `Core/Abstractions` |
| Реалізація в пам'яті | `InMemoryCatalogStore` | `Core/Storage` |
| Файлова реалізація | `FileCatalogStore` | `Core/Storage` |
| Сервіс | `CatalogService` | `Core/Services` |
| Composition root | `Program.cs` | `Cli` |

Залежності: `Cli → CatalogService → ICatalogStore ← InMemoryCatalogStore | FileCatalogStore`.
Сервіс отримує сховище через конструктор і не знає, яка саме реалізація стоїть за інтерфейсом;
конкретні класи створюються тільки в `Program.cs` (ручний DI, без `Microsoft.Extensions.DependencyInjection`).

Методи інтерфейсу: `List`, `GetById` (повертає `Product?`), `Add`, `Update`, `Remove`.
Операції сервісу: `Add`, `Receive` (прихід), `Issue` (видача), `Remove`, `All`, `Find`, `FindAll(Func<Product, bool>)`; подія `Changed`.

### Режими запуску

- Без аргументів: `InMemoryCatalogStore` із 15 записами `SampleData`; після виходу дані зникають.
- `--file`: `FileCatalogStore`, файл `data/catalog.json` створюється поруч із виконуваним файлом
  (`AppContext.BaseDirectory`, повний шлях виводиться в консоль); повторний запуск бачить попередні записи.

Формат файлу: JSON-масив `ProductDto` (відступи вмикнено), кирилиця екранується штатно (`System.Text.Json`).
У файл потрапляють DTO, а не сутності: `ToDto` при записі і `Product.FromDto` (з усіма інваріантами) при читанні.
Історія руху та статус товару у DTO поки не зберігаються.

Унікальність `id` перевіряє сховище (`InvalidOperationException`), решту інваріантів — сутність `Product`.

### Додаткові завдання лабораторної 5

1. **Декоратор `CachingCatalogStore`** (`Core/Storage`): приймає інший `ICatalogStore` у конструкторі, має той самий
   контракт і кешує `List` та `GetById`; `Add`/`Update`/`Remove` скидають кеш. Лічильники `Hits`/`Misses`
   виводяться наприкінці запуску з `--cache`.
2. **Пошук `FindAll(Func<Product, bool>)`** у `CatalogService` (у лабі 6 метод перейменовано з `Search`): умову передає викликач, сервіс фільтрує `List()`
   (підготовка до LINQ-звітів тижнів 6–7).
3. **`StoreFactory.Create(args, dataPath)`** (`Cli`): те саме складання сховища, що й у `Program.cs`, але в окремому
   класі; вмикається прапорцем `--factory`. Плюс фабрики — `Program.cs` лишається короткою при зростанні кількості
   реалізацій; мінус — додатковий рівень непрямості для двох сховищ. Фабрика лежить у `Cli`, тож `Core`
   по-давньому не знає конкретних реалізацій.

## Доменні події (лабораторна 6)

`CatalogService` піднімає подію `Changed` (`EventHandler<CatalogChangedEventArgs>`) після кожної **успішної** зміни стану:

| Операція | Вид (`CatalogChangeKind`) | `Delta` |
| -------- | ------------------------- | ------- |
| `Add` | `Added` | `+кількість` |
| `Receive` | `Received` | `+кількість` |
| `Issue` | `Issued` | `-кількість` |
| `Remove` | `Removed` | `-залишок` (залишок після = 0) |

Дані події: `Id`, `Kind`, `Delta`, `QuantityAfter`, `At`. Якщо операція кинула виняток (інваріант `Product` або відсутній запис),
подія не піднімається. `Core` не знає про консоль і файли: логер підписується в `Program.cs`.

Підписники в Cli:
1. локальний метод `OnCatalogChanged` — виводить рядок у консоль і дописує його в `logs/app.log`
   (`Path.Combine(AppContext.BaseDirectory, "logs", "app.log")`, каталог створюється кодом);
2. лямбда `(_, _) => changes++` — лічильник із замиканням над локальною змінною.

`service.Changed -= OnCatalogChanged` знімає логер: операція виконується, рядка в консолі й у журналі немає, лічильник продовжує рахувати.
Пошук `FindAll(Func<Product, bool>)` повертає значення, тому тут делегат `Func`, а не подія.

### Додаткові завдання лабораторної 6

1. **`INotificationSink`** (`Core/Abstractions`) з реалізаціями `ConsoleSink` і `FileSink` (`Cli/Sinks`) та `CompositeSink`;
   приймач передається сервісу через конструктор (`--sinks`). Порівняння з подією: приймач — обов'язкова залежність,
   яку не можна «відписати» під час роботи; подія — необов'язкова, підписники додаються й знімаються динамічно.
2. **`Action<string>` у `ProductCsvImporter.Load(path, onSkipped)`**: зворотний виклик для кожного пропущеного рядка;
   у Cli вмикається прапорцем `--verbose` при імпорті.
3. **Чому async-обробник події — це `async void`**: див. нижче.

#### async void і події
Тип `EventHandler<T>` повертає `void`, тому асинхронний обробник можна оголосити лише як `async void`. Чекати на завершення
такого обробника видавець подій не може (немає `Task`), а необроблений виняток у ньому не потрапляє в `try/catch` навколо
`Changed?.Invoke(...)`: він піднімається в контексті синхронізації й здатен завершити процес. Крім того, видавець іде далі,
не дочекавшись завершення обробки, тож порядок побічних ефектів стає непередбачуваним. Тому в `async void`-обробнику
весь код огортають у `try/catch`, а там, де потрібен результат чи очікування, використовують метод із `Task`.

## Звіти LINQ (лабораторна 7)

`ReportService` (`Core/Reports`) — чисті функції: приймають `IEnumerable<Product>`, повертають `IReadOnlyList<DTO>`
(`StockLine`, `GroupSummary`), не знають про сховище, консоль чи файли. `Program.cs` містить лише виклики й вивід,
жодного `Where` чи `GroupBy`.

| Підкоманда | Метод | Питання | Оператори |
| ---------- | ----- | ------- | --------- |
| `report-top` | `TopByQuantity` | 5 позицій із найбільшим залишком | `OrderByDescending`, `ThenBy`, `Take`, `Select` (через `TopBy`) |
| `report-low` | `LowStock` | Які позиції менші за поріг (< 10) | `Where`, `OrderBy`, `ThenBy`, `Select` |
| `report-groups` | `ByUnit` | Розподіл за одиницею виміру | `GroupBy`, `Count`, `Sum`, `OrderByDescending` |
| `report-sum` | `Totals` | Кількість, сума, середнє, максимум | `Count`, `Sum`, `Average`, `Max`, кортеж |
| `report-defer` | — | Демонстрація відкладеного виконання | `Where`, `Count()`, `ToList()` |

Порожнє джерело: `Totals` повертає нулі (перевірка `Count == 0` до `Average`/`Max`), решта методів повертає порожній список.
Топ-N має другий ключ `Sku` (`ThenBy`, `StringComparer.Ordinal`), тому порядок однаковий при кожному запуску.

### Відкладене виконання: коли виконується запит

`source.Where(...)` лише описує запит: у момент оголошення нічого не обробляється. Фактична робота починається при переборі
(`Count()`, `foreach`, `ToList()`). Тому в демо `report-defer` перший `query.Count()` дає 3 (дефіцитних позицій було три), а після
`source.Add(...)` другий виклик того самого `query.Count()` дає 4: запит виконується заново по зміненому джерелу.
`snapshot = query.ToList()` фіксує результат: після `source.Clear()` у знімку лишається 4, а сам запит уже повертає 0.
Звідси правило: якщо результат потрібен кілька разів або джерело може змінитися, матеріалізуйте його один раз через `ToList()`.

### Додаткові завдання лабораторної 7

1. **Join / GroupJoin** (`report-movements`, `report-activity`): друга колекція — журнал `JournalEntry`, який збирає підписник
   на подію `Changed` (лаба 6). `Join` додає до кожного запису журналу дані товару, `GroupJoin` показує й товари без руху.
2. **Метод-розширення `TopBy`** (`Core/Reports/EnumerableExtensions.cs`): `OrderByDescending` + `ThenBy` + `Take`;
   використано у двох звітах: `TopByQuantity` (`report-top`) і `TopUnits` (`report-top-units`).
3. **Синтаксис запитів** (`report-groups-query`): `from ... group ... into g ... select`. Результат той самий, що й у
   методному варіанті; відмінність — `group by` не приймає компаратор, тому ключ нормалізовано `ToLowerInvariant()`.
   Для групування читабельніший синтаксис запитів (ключ, `into`, `orderby`, `select` йдуть зверху вниз), для `Where`/`Take`/`ThenBy`
   — ланцюжок методів.
4. **Stopwatch на 100 000 записів** (`report-bench`): порівнюється запит, що перебирається тричі (`Count`, `Sum`, `Max`),
   з варіантом, де результат один раз матеріалізовано `ToList()`; обидва варіанти мають дати однакові значення.

## Асинхронність, скасування, тести (лабораторна 8)

### Що стало асинхронним
- `ICatalogImporter.LoadAsync` / `JsonCatalogImporter` — справжній async-ввід-вивід: `FileStream(..., useAsync: true)` і
  `JsonSerializer.DeserializeAsync`, без `Task.Run`.
- `CatalogService.ImportAsync(importer, path, ct, progress)` — приймає імпортер параметром (ручний DI), для кожного доданого запису
  піднімає подію `Added`; імпорт ідемпотентний (існуючі `id` пропускаються).
- Решта (`Add`, `Receive`, `Issue`, звіти) лишилась синхронною: вони працюють у пам'яті, без введення-виведення.

### Помилки
| Тип | Коли | Приклад |
| --- | ---- | ------- |
| `ArgumentException` / `ArgumentOutOfRangeException` | некоректний аргумент | порожній SKU, від'ємна кількість приходу |
| `DomainException` | порушення бізнес-правила | видача більша за залишок, запис не знайдено, дубль `id`, запис №N у файлі невалідний |
| `StorageException` (з `InnerException`) | технічна помилка | пошкоджений JSON |
| `OperationCanceledException` | очікуване скасування | Ctrl+C, таймаут |

### Імпорт у Cli
```bash
dotnet run --project src/Cli -- import-json                       # data/import.json: Імпортовано записів: 17
dotnet run --project src/Cli -- import-json --file                # те саме у файлове сховище; другий запуск: 0 (ідемпотентність)
dotnet run --project src/Cli -- import-json data/import_bad.json  # Дані відхилено: Запис 3: ...
dotnet run --project src/Cli -- import-json data/import_broken.json   # Помилка читання даних: ...
dotnet run --project src/Cli -- import-json nope.json             # Файл не знайдено: ...
```

### Як перевірити скасування
```bash
dotnet run --project src/Cli -- import-json --slow                    # потім Ctrl+C протягом 5 с: "Імпорт скасовано."
dotnet run --project src/Cli -- import-json --slow --timeout=2        # таймаут: "Імпорт скасовано." і причина
dotnet run --project src/Cli -- import-json --slow --stream --progress --timeout=2
```
`--slow` додає декоратор `SlowCatalogImporter` (затримки, що реагують на токен), без нього імпорт 17 записів триває мілісекунди.
Токен: Cli (`Ctrl+C` + `--timeout`, зв'язані через `CreateLinkedTokenSource`) → `ImportAsync` → `LoadAsync` / `StreamAsync`.

### Як запустити тести
```bash
bash lab08_setup.sh      # один раз: DomainException у сутностях, проєкт tests/Core.Tests, dotnet test
dotnet test              # далі
```
Проєкт `tests/Core.Tests` посилається лише на `Core`. Тести не читають `data/`; один тест із тимчасовим файлом видаляє його у `finally`.
Покриття: `dotnet test --collect:"XPlat Code Coverage"`.

### Додаткові завдання лабораторної 8
1. **`IAsyncEnumerable<Product>`**: `ICatalogImporter.StreamAsync` з `[EnumeratorCancellation]`, `CatalogService.ImportStreamAsync` (`await foreach`), прапорець `--stream`.
2. **Зв'язані токени**: `CreateLinkedTokenSource(userToken, timeoutToken)` у `AsyncImportCommand`; тест `ImportAsync_WhenTimeoutFires_...` доводить, що спрацював таймаут, а не користувач.
3. **`IProgress<int>`**: `ImportAsync` звітує відсотками, `ImportStreamAsync` кількістю; `ConsoleProgress` у Cli (`--progress`). Власна синхронна реалізація, бо `Progress<T>` викликає обробник через пул потоків і рядок може з'явитися після підсумку.
4. **Покриття**: див. команду вище; не покритими лишаються Cli (вивід) і `FileCatalogStore` (дисковий ввід-вивід), що прийнятно для модульних тестів Core.

## Шляхи, JSON, конфігурація, secrets (лабораторна 9)

### Шляхи
Літералів шляхів у коді немає (`grep -rn 'C:\\\|/home/' src --include=*.cs` порожній). Шляхи будуються через `Path.Combine`, бо роздільник каталогів
залежить від ОС (`\` у Windows, `/` у Linux і macOS), а конкатенація рядків із `"\"` на Linux дає некоректний шлях.
Відносний шлях рахується від `AppContext.BaseDirectory` (каталог застосунку), а не від `Environment.CurrentDirectory`
(залежить від способу запуску). Тому `dotnet run` з кореня solution і з `src/Cli` дає один і той самий файл даних.

### Профілі
Профіль обирається змінною `CROSSAPP_ENVIRONMENT` (за замовчуванням `Development`).

| Профіль | Файл | Логування | Розташування даних |
| ------- | ---- | --------- | ------------------ |
| Development | `appsettings.Development.json` | `MinimumLevel = Debug` | `<каталог застосунку>/data/items.json` |
| Production | `appsettings.Production.json` | `MinimumLevel = Warning` | `LocalApplicationData/CrossApp/data/items.json` (`Storage:UseUserDataFolder = true`) |

### Таблиця ключів
| Ключ | Значення за замовчуванням | Призначення | Змінна середовища |
| ---- | ------------------------- | ----------- | ----------------- |
| `Storage:DataPath` | `data` | каталог даних (відносний або абсолютний) | `CROSSAPP_Storage__DataPath` або `CROSSAPP_DATA_PATH` |
| `Storage:FileName` | `items.json` | ім'я файлу даних | `CROSSAPP_Storage__FileName` |
| `Storage:UseUserDataFolder` | `false` | дані в каталозі користувача | `CROSSAPP_Storage__UseUserDataFolder` |
| `Logging:MinimumLevel` | `Information` | мінімальний рівень логу | `CROSSAPP_Logging__MinimumLevel` |
| `Warehouse:DefaultUnit` | `шт` | одиниця виміру за замовчуванням | `CROSSAPP_Warehouse__DefaultUnit` |
| `EnvironmentName` | `Development` | назва профілю | `CROSSAPP_EnvironmentName` |
| `Integration:ApiKey` | (немає) | секрет, лише user-secrets або env | `CROSSAPP_Integration__ApiKey` |

### Порядок джерел конфігурації (пізніше перекриває раніше)
`appsettings.json` → `appsettings.{Environment}.json` → user-secrets → змінні середовища (`CROSSAPP_`) → аргументи (`--Storage:DataPath=tmp`).
Проста змінна `CROSSAPP_DATA_PATH` перекриває `Storage:DataPath`. У змінних середовища двокрапка замінюється на `__`.

### Приклади змінних
```powershell
# PowerShell
$env:CROSSAPP_DATA_PATH = "$env:TEMP\crossapp-data"
$env:CROSSAPP_Integration__ApiKey = "from-env"
$env:CROSSAPP_ENVIRONMENT = "Production"
dotnet run --project src/Cli -- export
```
```bash
# bash
CROSSAPP_DATA_PATH=/tmp/crossapp-data dotnet run --project src/Cli -- export
CROSSAPP_Integration__ApiKey=from-env dotnet run --project src/Cli -- config
CROSSAPP_ENVIRONMENT=Production dotnet run --project src/Cli -- config
dotnet run --project src/Cli -- config --Storage:FileName=other.json    # аргумент командного рядка
```

### Secrets
У репозиторії є лише `UserSecretsId` у `src/Cli/Cli.csproj`, значення ключа лежить поза репозиторієм:

| ОС | Розташування `secrets.json` |
| -- | --------------------------- |
| Linux, macOS | `~/.microsoft/usersecrets/<UserSecretsId>/secrets.json` |
| Windows | `%APPDATA%\Microsoft\UserSecrets\<UserSecretsId>\secrets.json` |

```bash
dotnet user-secrets init --project src/Cli
dotnet user-secrets set "Integration:ApiKey" "local-dev-key" --project src/Cli
dotnet user-secrets list --project src/Cli
```
Консоль друкує лише «присутній, довжина N». У `appsettings.json` секретів немає. user-secrets призначені для розробки; у розгорнутому
застосунку використовують змінні середовища або спеціалізоване сховище секретів.

### Експорт і імпорт колекції в JSON
```bash
dotnet run --project src/Cli -- export [шлях]    # уся колекція в JSON (за замовчуванням файл даних із конфігурації)
dotnet run --project src/Cli -- import [шлях]    # async-імпорт цього файлу (лаба 8)
```
Формат: масив `ProductDto` у camelCase (`id`, `sku`, `name`, `unit`, `quantity`), з відступами, кирилиця без `\uXXXX`
(`JavaScriptEncoder.UnsafeRelaxedJsonEscaping`). Запис атомарний: спочатку `.tmp`, потім `File.Move(..., overwrite: true)`.
Читання повторно проходить інваріанти (`Product.FromDto`).

### Налаштування і тести
```bash
bash lab09_setup.sh     # пакети в Cli, копіювання appsettings, user-secrets, .gitignore, build, test
```
Демо-вхідні файли лаб 3 і 8 (`data/sample.csv`, `data/import.json`) вказуються відносно робочого каталогу, запускайте їх з кореня solution.

## Minimal API (лабораторна 10)

`src/Api` це друга точка входу поруч із Cli: обидва проєкти використовують той самий `Core`, а Core не залежить від ASP.NET Core.
Доменна сутність `Product` у JSON не віддається: контракт описують `Api.Contracts.ProductDto` (вихідний) і `SaveProductRequest` (вхідний).

### Запуск
```bash
dotnet run --project src/Api --urls http://localhost:5080     # або профіль http із Properties/launchSettings.json
```
Порт зафіксовано: **5080**. У Development доступні `GET /openapi/v1.json` (документ OpenAPI) і `http://localhost:5080/scalar/v1` (Scalar UI);
у Production ці маршрути не реєструються. Перевірка стану: `GET /health`. Файл `src/Api/Api.http` містить готові запити.
Режим сховища: `Storage:Mode` у `src/Api/appsettings.json` (`Memory` за замовчуванням або `File`).

### Маршрути
| Метод | Шлях | Тіло | Коди відповідей |
| ----- | ---- | ---- | --------------- |
| GET | `/api/products?page=&pageSize=&search=` | — | 200 `{ items, total, page, pageSize }`; 400 (page < 1, pageSize поза 1..100) |
| GET | `/api/products/low-stock?threshold=5` | — | 200 список; 400 (threshold < 0) |
| GET | `/api/products/{id}` | — | 200 `ProductDto`; 404 |
| POST | `/api/products` | `SaveProductRequest` | 201 + `Location`; 400 (валідація, зіпсований JSON, порожнє тіло); 409 (артикул уже існує) |
| PUT | `/api/products/{id}` | `SaveProductRequest` | 200; 400; 404; 409 |
| DELETE | `/api/products/{id}` | — | 204; 404 |

Правила валідації (`SaveProductRequestValidator`, FluentValidation): `Sku` обов'язковий; `Name` обов'язкова, до 200 символів; `Unit` обов'язкова, до 20 символів;
`Quantity` не від'ємна. Помилки повертаються як `ValidationProblem` (400) зі словником `errors`, ключі `Sku`, `Name`, `Unit`, `Quantity`.
`DomainException` перетворюється на `409 Conflict` (`ApiExceptionHandler`); неочікуваний виняток дає `500` без стека, типів і шляхів
(деталі лише в журналі сервера).

### Приклади curl
```bash
curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
  -d '{"sku":"A-100","name":"Цемент М400","unit":"мішок","quantity":40}'
# HTTP/1.1 201 Created, Location: /api/products/<id>

curl -i http://localhost:5080/api/products/<id>                    # 200
curl -i -X PUT http://localhost:5080/api/products/<id> -H "Content-Type: application/json" \
  -d '{"sku":"A-100","name":"Цемент М500","unit":"мішок","quantity":55}'
curl -i -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
  -d '{"sku":"","name":"X","unit":"","quantity":-1}'                # 400 з errors
curl -i -X DELETE http://localhost:5080/api/products/<id>           # 204
curl -i http://localhost:5080/api/products/<id>                     # 404
```

### Час життя сервісів у DI
`ICatalogStore` зареєстровано як **Singleton**: інакше кожен запит отримував би нове порожнє сховище, і дані зникали б між запитами. Оскільки Singleton
обслуговує паралельні запити, `InMemoryCatalogStore` і `FileCatalogStore` захищають доступ через `lock`. Валідатор теж Singleton (не має стану).
Scoped (один екземпляр на запит) знадобиться на тижні 11 для `DbContext`; Transient (новий екземпляр щоразу) годиться для легких службових об'єктів без стану.
Контракт `ICatalogStore` лишається синхронним (рішення лаби 9: не створювати другий несумісний контракт); асинхронність живе в імпортері (лаба 8).

### Тести
```bash
bash lab10_setup.sh      # Api у solution, tests/Api.Tests (WebApplicationFactory), build, test
dotnet test
```

### Додаткові завдання лабораторної 10
1. **Пагінація і пошук**: `GET /api/products?page=1&pageSize=20&search=...` повертає `{ items, total, page, pageSize }` (єдиний контракт списку).
2. **FluentValidation** через `AddEndpointFilter<ValidationFilter<SaveProductRequest>>()`: правила в `SaveProductRequestValidator`, обробник їх не перевіряє.
3. **`DomainException` -> 409 Conflict** окремим `IExceptionHandler` (`ApiExceptionHandler`), приклад: дубль артикула.
4. **Інтеграційні тести** `tests/Api.Tests` на `WebApplicationFactory<Program>`: POST -> 201, GET за Location -> 200, 400, 404, 409, пагінація, OpenAPI лише в Development.

## EF Core + SQLite (лабораторна 11)

Api зберігає дані в SQLite: один файл `src/Api/data/app.db`, сервер БД не потрібен (рушій приходить пакетом
`Microsoft.EntityFrameworkCore.Sqlite`). Маршрути, DTO і JSON тижня 10 не змінилися: змінилася лише реєстрація сховища в DI.

### Напрямок залежностей
`Core` (домен, `ICatalogStore`, без EF) ← `Infrastructure` (EF Core: `AppDbContext`, `EfCatalogStore`, `Migrations/`) ← `Api` (реєстрація в `Program.cs`).
`Cli` → `Core` як і раніше (in-memory / JSON-сховища лишилися в Core для консолі).

### Схема
| Таблиця | Поля | Ключі й обмеження |
| ------- | ---- | ----------------- |
| `Products` | `Id` TEXT(32), `Sku` TEXT(32), `Name` TEXT(200), `Unit` TEXT(20), `Quantity` INTEGER | PK `Id`; `Sku`, `Name`, `Unit` NOT NULL; унікальний індекс `IX_Products_Sku` |
| `Batches` | `Id` INTEGER (автоінкремент), `ProductId` TEXT(32), `Amount` INTEGER, `ReceivedAt` TEXT | PK `Id`; FK `ProductId` → `Products.Id` ON DELETE CASCADE |
| `__EFMigrationsHistory` | `MigrationId`, `ProductVersion` | які міграції вже застосовано |

Зв'язок 1:N: один `ProductRow` — багато `BatchRow` (журнал надходжень). `Quantity` у `Products` — поточний залишок,
`Batches` — незмінний аудит. Новий товар із ненульовою кількістю отримує першу партію (початкове надходження);
`PUT` змінює товар, але партій не створює. Доменний `Product` не змінено і навігації до партій не має:
`ProductRow` ↔ `Product` перетворюються в `EfCatalogStore` лише через `Product.Create`.

### Конфігурація
| Ключ | Значення за замовчуванням | Змінна середовища |
| ---- | ------------------------- | ----------------- |
| `ConnectionStrings:AppDb` | `Data Source=data/app.db` | `ConnectionStrings__AppDb` |

Відносний шлях перетворюється на абсолютний від `ContentRootPath` Api (`Path.Combine` + `Path.GetFullPath`),
каталог створюється автоматично, зовнішні ключі вмикаються (`Foreign Keys=True`). Тому `dotnet run` і `dotnet ef`
працюють з тим самим файлом незалежно від поточного каталогу.

### Міграції
```bash
bash lab11_setup.sh            # dotnet-ef 10.x, Infrastructure у solution, InitialCreate, database update, тести
dotnet tool install --global dotnet-ef --version "10.*"    # один раз на машину (або tool update)
dotnet ef migrations add InitialCreate --project src/Infrastructure --startup-project src/Api
dotnet ef database update      --project src/Infrastructure --startup-project src/Api
dotnet ef migrations list      --project src/Infrastructure --startup-project src/Api
dotnet ef migrations script    --project src/Infrastructure --startup-project src/Api   # SQL для перегляду
```
Нова зміна моделі: `dotnet ef migrations add <Назва> ...`, потім `database update`. Файли `src/Infrastructure/Migrations/`
комітяться; `*.db`, `*.db-shm`, `*.db-wal` — у `.gitignore`. У Development Api сам застосовує міграції під час старту
(`Database.Migrate()`); у Production — лише командою `dotnet ef database update`.

### Як скинути БД
```bash
dotnet ef database drop --force --project src/Infrastructure --startup-project src/Api   # або: rm src/Api/data/app.db
dotnet ef database update --project src/Infrastructure --startup-project src/Api        # схема відтворюється з міграцій
```

### Перевірка
```bash
sqlite3 src/Api/data/app.db ".tables"                    # Batches  Products  __EFMigrationsHistory
sqlite3 src/Api/data/app.db ".schema Batches"            # FOREIGN KEY ... ON DELETE CASCADE
sqlite3 -header -column src/Api/data/app.db "SELECT p.Sku, p.Quantity, b.Amount, b.ReceivedAt FROM Products p LEFT JOIN Batches b ON b.ProductId = p.Id;"
dotnet run --project src/Api --urls http://localhost:5080
curl -s -X POST http://localhost:5080/api/products -H "Content-Type: application/json" \
  -d '{"sku":"A-100","name":"Цемент М400","unit":"мішок","quantity":40}'
# Ctrl+C, знову dotnet run ... -> GET /api/products повертає той самий запис
```
Повторний артикул: перевірка в маршруті дає 409; якщо два запити прийдуть одночасно, унікальний індекс БД кине
`DbUpdateException`, а `EfCatalogStore` перетворить її на `DomainException` → теж 409, не 500.

### Тести
`tests/Api.Tests`: інтеграційні тести працюють з окремим тимчасовим файлом SQLite (`ApiFactory`, ключ
`ConnectionStrings:AppDb`), не чіпаючи `data/app.db`; `PersistenceTests` — запис переживає перезапуск застосунку;
`EfCatalogStoreTests` — мапінг через `Product.Create`, перша партія, каскадне видалення, дубль артикула → `DomainException`
(SQLite `:memory:` + `EnsureCreated`, бо БД тимчасова); `SqliteConnectionStringsTests` — побудова шляху.

## Blazor-клієнт Web (лабораторна 12)

`src/Web` — другий клієнт того самого Api (поруч із Cli). Web **не посилається на Infrastructure і не має рядка підключення**:
він знає лише базову адресу Api, маршрути `/api/products` і структуру JSON. Сервер (Api + Core) — єдине джерело даних і бізнес-правил.

### Режим і де виконується код
Шаблон `dotnet new blazor --interactivity Server --all-interactive` — **Blazor Web App, Interactive Server**.
C#-код компонентів (`Products.razor`, `ProductEdit.razor`, `ProductsApiClient`) виконується **на сервері Web** (порт 5090).
Браузер отримує лише HTML і оновлення інтерфейсу через з'єднання SignalR (`/_blazor`), а події (кліки, введення) йдуть назад тим самим каналом.
HTTP-запити до Api робить **сервер Web** (server-to-server), тому браузерний CORS на них не діє.

### Запуск (два процеси)
```bash
dotnet run --project src/Api --urls http://localhost:5080     # термінал 1: Api + SQLite
dotnet run --project src/Web --urls http://localhost:5090     # термінал 2: Web
# браузер: http://localhost:5090/products ; Scalar Api: http://localhost:5080/scalar/v1
curl -s http://localhost:5080/api/products                    # перевірка контракту перед UI
```
Спочатку Api, потім Web. Без Api сторінка покаже «Api недоступний. Перевірте, чи запущено src/Api.»

### Конфігурація
| Проєкт | Ключ | Значення | Змінна середовища |
| ------ | ---- | -------- | ----------------- |
| Web | `Api:BaseUrl` | `http://localhost:5080` | `Api__BaseUrl` |
| Web | `Web:LowStockThreshold` | `10` (підсвітка залишку) | `Web__LowStockThreshold` |
| Api | `Cors:WebOrigin` | `http://localhost:5090` | `Cors__WebOrigin` |

У `.razor` і `.cs` файлах Web немає жодної адреси: `ProductsApiClient` реєструється через
`AddHttpClient<ProductsApiClient>(c => c.BaseAddress = new Uri(Api:BaseUrl))` у `src/Web/Program.cs`.

### CORS
Api має політику `web` (`AddCors` + `UseCors("web")` до `MapProducts()`), яка дозволяє лише origin з `Cors:WebOrigin`.
У режимі Interactive Server вона не потрібна: запит до Api робить сервер Web, а не браузер. Вона потрібна, коли той самий Api
викликає код **у браузері** з іншим origin (Blazor WebAssembly, JS): без заголовка `Access-Control-Allow-Origin` браузер
не віддасть відповідь скрипту («blocked by CORS policy»), а для POST/PUT з JSON навіть не надішле запит після невдалого preflight (OPTIONS).
Scalar працює без CORS, бо його сторінку віддає сам Api — це той самий origin. CORS не є захистом Api: curl і сервери його ігнорують.

### Сторінки
| Сторінка | Маршрут UI | Виклик Api | Коди відповіді |
| -------- | ---------- | ---------- | -------------- |
| Список (таблиця, пошук, сторінки, підсвітка залишку < 10) | `/products` | `GET /api/products?page=&pageSize=10&search=` | 200 |
| Видалення з підтвердженням (у списку) | `/products` | `DELETE /api/products/{id}` | 204, 404 |
| Створення | `/products/new` | `POST /api/products` | 201, 400, 409 |
| Редагування: завантаження | `/products/{id}` | `GET /api/products/{id}` | 200, 404 |
| Редагування: збереження | `/products/{id}` | `PUT /api/products/{id}` | 200, 400, 404, 409 |

Обробка збоїв: недоступний Api → «Api недоступний…» з кнопкою «Спробувати ще раз»; неіснуючий id → «не знайдено (404)»;
400 → загальне «Дані не пройшли перевірку.» + повідомлення біля кожного поля зі словника `errors`; 409 → текст доменного правила.
DataAnnotations у `ProductModel` — лише зручність: їх можна вимкнути прапорцем на формі, і тоді перевіряє сервер (400).

Скріншот списку: у папці фото/відео на Google Drive.

### Додаткові завдання лабораторної 12
1. **Видалення з підтвердженням** («Видалити?» Так/Ні в рядку) і оновлення списку запитом до Api без перезавантаження сторінки.
2. **Пошук і сторінки на боці Api** (`search`, `page`, `pageSize`), а не фільтрація в UI.
3. **Спільний `src/Contracts` для Api і Web — розглянуто, не впроваджено.** Плюси: одне визначення DTO, компілятор ловить розбіжності.
   Мінуси: Web і Api зв'язуються збіркою (кожна зміна DTO — перезбірка обох і одночасне розгортання), у Web потрапляють типи сервера,
   клієнт перестає бути «будь-яким HTTP-клієнтом». Для курсу залишено незалежні моделі: контракт — це JSON, а не спільна dll.
4. **Скасування запитів** через `CancellationTokenSource`: новий пошук/сторінка скасовує попередній запит, вихід зі сторінки — поточний (`IDisposable`).

### Тести
`tests/Web.Tests` — `ProductsApiClient` із заглушкою `HttpMessageHandler`: розбір 200 (сторінка списку, пошук у query), 201, 400 (`errors` по полях),
404, 409 (`detail`), 500, недоступний Api. `tests/Api.Tests/CorsTests` — заголовок `Access-Control-Allow-Origin` для origin Web,
його відсутність для чужого origin, preflight `OPTIONS` для POST.

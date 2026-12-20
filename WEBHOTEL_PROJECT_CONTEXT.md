# WebHotelSystem — контекст проекта и журнал работы

> **Версия:** 9 · **Обновлено:** 20.12.2026
> **Назначение:** единый источник подтверждённого контекста для следующих задач по проекту: архитектура, схема данных, карта маршрутов, бизнес-правила, известные дефекты, чек-лист и журнал. При продолжении работы сверяйся с этим файлом и актуальным состоянием репозитория: документация может отставать от кода.

> `ISL_PROJECT_CONTEXT.md` относится к другому проекту (маркетплейсу ISL). Не переносить из него конфигурацию, требования, планы и команды в WebHotelSystem.

---

## 1. Правила ведения контекста

- Отмечать пункт `[x]` только после того, как результат выполнен и проверен; незавершённые пункты оставлять `[ ]`.
- После завершённой задачи добавлять короткий пункт в журнал обновлений: что изменилось и как проверено. Не выдумывать даты, проверки и требования, которых нет в истории.
- Перед изменением файлов проверять их текущее состояние и сохранять пользовательские незакоммиченные правки.
- Не записывать в документацию пароли, токены и рабочие секреты. Не выполнять восстановление базы без явного согласования: оно заменяет данные.
- Не считать наличие файла доказательством завершённости функции; при необходимости проверять реализацию и тесты.
- Этот чек-лист — журнал уже известных задач, а не разрешение самостоятельно начинать новые функции.
- Список дефектов в разделе 9 — результат статического анализа кода. Исправлять их только по запросу пользователя; после исправления переносить пункт в журнал.

---

## 2. О проекте

WebHotelSystem — учебная система управления гостиницей из двух ASP.NET Core приложений в одном решении `WebHotelSystem.sln`:

| Проект | Тип | Назначение | Адрес (launchSettings, профиль `http`) |
|---|---|---|---|
| `WebHotelSystem` | ASP.NET Core MVC + Razor Views | Веб-интерфейс для сотрудников (администрация и клининг) | `http://localhost:5066` (https: `7071`) |
| `WebHotelSystem.API` | ASP.NET Core Web API (контроллеры) | REST-доступ к номерам, клиентам и заказам | `http://localhost:5247` (https: `7095`) |

Оба приложения подключаются к **одной** базе PostgreSQL, но имеют **собственные копии** моделей и `HotelDbContext` (общей библиотеки нет). Копии сейчас расходятся — см. раздел 5.

### Стек

- .NET 10 (`net10.0`), C#, `Nullable` и `ImplicitUsings` включены.
- Entity Framework Core 10 (`Microsoft.EntityFrameworkCore.Design` 10.0.11 в MVC / 10.0.12 в API), `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3.
- API: `Microsoft.AspNetCore.OpenApi` 10.0.5, `Scalar.AspNetCore` 2.17.10 (Scalar и `/openapi/v1.json` только в `Development`).
- Фронтенд MVC: Bootstrap + jQuery + jquery-validation(-unobtrusive) из `wwwroot/lib`, шрифты Google Fonts (DM Sans, Playfair Display), собственные CSS на каждую страницу.
- IDE: JetBrains Rider (в репозитории есть `.idea/`, `.junie/`).
- Подход к БД — **database-first**: модели получены scaffold'ом (`partial`-классы, `OnModelCreatingPartial`). Миграций EF Core нет; схема живёт только в самой базе и бэкапах.
- Тестовых проектов нет.

### Git

- Ветки: `master` (основная, отстаёт — последний коммит от 12.09.2026), `feature` (рабочая, вся актуальная разработка). Remote: `origin`.
- В Git не отслеживаются: `README.md`, `README.ru.md`, `scripts/`, `.junie/`, `.idea/`, `ISL_PROJECT_CONTEXT.md`, `.DS_Store`. `WEBHOTEL_PROJECT_CONTEXT.md` отслеживается.
- `.gitignore`: `bin/`, `obj/`, `/packages/`, `riderModule.iml`, `/_ReSharper.Caches/`, `/backups/`.

### Структура репозитория

```text
WebHotelSystem.sln
WEBHOTEL_PROJECT_CONTEXT.md      этот файл
README.md / README.ru.md         руководства (EN/RU)
scripts/                         backup-database.sh, restore-database.sh (pg_dump/pg_restore),
                                 add-bookings-created-at.sql (изменение схемы, раздел 4)
.junie/plans/                    план Cleaning CRUD (файл назван apartment-details-test-guide.md)

WebHotelSystem/                  MVC
  Program.cs                     DI: AddControllersWithViews + HotelDbContext(Npgsql); маршрут по умолчанию
  Controllers/                   Home, Apartment, Booking, Client, GuestOrder, Cleaning, HotelWifiSettings
  Models/                        Apartment, Booking, Cleaning, Client, GuestOrder, HotelWifiSetting, ErrorViewModel
  Data/HotelDbContext.cs         актуальный scaffold схемы БД
  ViewModels/                    формы и DTO представлений (см. раздел 6)
  Views/<Controller>/            Razor-страницы, Shared/_Layout.cshtml
  wwwroot/css/                   стили по страницам (apartmentStyle, apartmentdetails, bookings, cleaning, guestorders, ...)
  wwwroot/js/bookings.js         шахматка: drag & drop, окно деталей, подсчёт ночей в форме (без библиотек)

WebHotelSystem.API/              Web API
  Program.cs                     DI: AddControllers + OpenApi + HotelDbContext + IWebHotelService(Scoped)
  Controllers/                   ApartmentController, ClientController, OrderController
  Services/                      IWebHotelService + WebHotelService (вся бизнес-логика + ToDto-конвертеры)
  DTOs/ , DTOs/Responses/        входные и выходные DTO
  Models/, Data/                 УСТАРЕВШИЙ scaffold схемы (до пересоздания 18.11.2026)
  Tewf.cs                        мусорный тестовый класс, не используется
  WebHotelSystem.API.http        шаблонный запрос к /weatherforecast (не существует)
```

---

## 3. Архитектура и принятые паттерны

### MVC (`WebHotelSystem`)

- Контроллеры получают `HotelDbContext` через конструктор и работают с ним **напрямую** (слоя сервисов нет).
- Маршрут по умолчанию: `{controller=Apartment}/{action=ApartmentList}/{id?}` — корень сайта открывает список номеров, а не `Home/Index`. Главная (`Home/Index`) доступна по ссылке-бренду в навбаре.
- `ClientController.ClientList` имеет атрибутный маршрут `client/list`.
- Пайплайн: `UseExceptionHandler("/Home/Error")` + HSTS вне Development, `UseHttpsRedirection`, `UseRouting`, `UseAuthorization` (аутентификации нет), `MapStaticAssets`.
- **Эталонный паттерн (новый код)** — `CleaningController`, `ApartmentController.EditApartment`, `GuestOrderController.UpdateGuestOrder`:
  - отдельные ViewModels для форм, сущности EF в формы не передаются;
  - `[ValidateAntiForgeryToken]` на POST, серверная валидация через DataAnnotations + ручные проверки (существование номера, уникальность);
  - даты `CreatedAt`/`UpdatedAt` ставит сервер (`DateTime.Now`), из формы не принимаются;
  - для уникальных ограничений — проверка заранее + перехват `DbUpdateException` с `PostgresException.SqlState == "23505"` и именем ограничения;
  - запросы на чтение — `AsNoTracking()` и проекция в ViewModel;
  - сообщения об ошибках — на русском.
- **Старый паттерн** (Client, HotelWifiSettings, GuestOrder.Create, Apartment.Create): привязка сущностей напрямую, нет антифорджери-проверки на части POST, нет обработки нарушений уникальности, сообщения на английском. При доработке этих мест переводить на эталонный паттерн.
- UI: русскоязычный интерфейс (кроме пунктов навбара и части сообщений валидации). Каждая страница подключает собственный CSS через `<link>` внутри view. Визуальный эталон — `ApartmentList.cshtml` + `apartmentStyle.css` (список-карточки) и `apartmentdetails.css` (формы).
- Главная (`Home/Index`) — выбор «рабочего пространства»: **Администрация** → `Apartment/ApartmentList`, **Клининг** → `Cleaning/Index`. Ролей/авторизации нет, это только навигация.

### API (`WebHotelSystem.API`)

- Трёхслойная схема: Controller → `IWebHotelService` (один сервис на все сущности) → `HotelDbContext`.
- Ответы — DTO из `DTOs/Responses`, конвертация — приватные `ToDto(...)` в `WebHotelService`.
- Стиль маршрутов нестандартный, «глагол/сущность=параметр»: `api/view/apartment=5`, `api/edit/client=3`. В комментариях контроллера обсуждалась альтернатива `api/{model}/{action}/{params}`; решение не принято.
- Валидация DTO — DataAnnotations + автоматический 400 от `[ApiController]`.
- Аутентификации, CORS, обработки ошибок, логирования нет.

---

## 4. Схема базы данных (по MVC `HotelDbContext` — актуальной копии)

Все таблицы в PostgreSQL, имена в snake_case. Даты — `timestamp without time zone`, по умолчанию `now()`.

**Важно:** связи на номер идут **не по `apartments.id`, а по альтернативному ключу `apartments.app_number`** (поле `AppNumb` в зависимых таблицах хранит номер комнаты, например `101`). Поэтому смена `AppNumber` при наличии связанных записей запрещена (`ApartmentController.EditApartment`).

| Таблица | Поля | Ограничения / связи |
|---|---|---|
| `apartments` | `id`, `app_number` int, `floor` int, `is_balcon` bool, `is_front` bool (def `true`), `is_ready` bool, `price_per_night` numeric, `rooms` smallint (def 1), `updated_at` | `app_number` UNIQUE |
| `clients` | `id`, `client_name` (64), `email` (256), `phone_number` (16), `guest_count` smallint (def 1), `reg_status` (16, def `'unregistred'`), `created_at`, `updated_at` | `email` UNIQUE, `phone_number` UNIQUE |
| `bookings` | `id`, `app_numb` → `apartments.app_number`, `guest_id` → `clients.id` (nullable = бронь без гостя / блокировка), `amount_nights` smallint (def 1), `booking_start`, `booking_end`, `created_at` (def `now()`, добавлена 20.12.2026), `updated_at` (без default) | FK `settings_app_numb_fkey`, `bookings_guest_id_fkey`. Ограничения на пересечение дат в БД **нет** — проверяет `BookingController` |
| `guest_orders` | `id`, `app_numb` → `apartments.app_number`, `guest` → `clients.id`, `description` (300), `order_status` (32, def `'new'`), `realised_by` (32, nullable), `created_at`, `updated_at` | FK `guest_orders_app_numb_fkey`, `guest_orders_guest_fkey` |
| `cleaning` | `id`, `app_numb` → `apartments.app_number`, `cleaning_status` (32, def `'in process'`), `realised_by` (32, nullable), `created_at`, `updated_at` | `app_numb` UNIQUE (`cleaning_app_numb_key`) → одна запись уборки на номер (1:1) |
| `hotel_wifi_settings` | `id` (sequence `settings_id_seq`), `app_numb` → `apartments.app_number`, `wifi_name` (32), `wifi_password` (32), `updated_at` | `wifi_name` UNIQUE, `wifi_password` UNIQUE |

Особенности:
- Написание значений в БД с опечатками — так исторически: `'registred'`, `'unregistred'`, `is_balcon`. Не «исправлять» строковые значения без миграции данных: на них завязаны фильтры (`ClientList` показывает только `reg_status = 'registred'`).
- Статусы заказов: в БД по умолчанию `'new'`, а UI оперирует `New` / `InProgress` / `Completed` / `Cancelled`. MVC создаёт заказы со статусом `New`; API пока пишет `new`. Регистр приводится `GuestOrderController.NormalizeOrderStatus` (карточка, сохранение) и локальной `NormalizeStatus` в `GuestOrders.cshtml` (список, счётчики).
- Статусы уборки — свободный текст до 32 символов (перечень не согласован).
- Модели MVC: `Apartment.AppNumber`/`Floor` — `int`, `Rooms` — `short`.
- **Изменения схемы вне scaffold** (миграций нет — применяются SQL-скриптами из `scripts/`, после бэкапа):
  - 20.12.2026 — `scripts/add-bookings-created-at.sql`: `bookings.created_at timestamp NOT NULL DEFAULT now()` (идемпотентно, `ADD COLUMN IF NOT EXISTS`). Применён к локальной `web_hotel_system`; бэкап перед этим — `backups/web_hotel_system_20261220_153400_51218.dump`. При разворачивании базы из старого бэкапа скрипт нужно применить заново. Поле добавлено вручную в `Models/Booking.cs` и `HotelDbContext` — при повторном scaffold оно появится само.

---

## 5. Расхождение моделей MVC и API

18.11.2026 (коммит `5655403 after rescaffold update(pre-booking)`) модели MVC были пересозданы по новой схеме; модели API **остались от старой схемы**. Сборка API проходит, но обращение к изменённым таблицам, скорее всего, упадёт в рантайме (проверить на базе).

| Сущность | API (старое) | MVC / БД (актуальное) |
|---|---|---|
| `Booking` | `AppBookId` → `apartments.id`, `Status`, `Description`, `CreatedAt` | `AppNumb` → `app_number`, `GuestId`, `AmountNights`, `BookingStart`, `BookingEnd` |
| `HotelWifiSetting` | есть колонка `isavalaible`, PK `settings_pkey` | колонки нет, PK `hotel_wifi_settings_pkey` |
| `Apartment` | `AppNumber`, `Floor` — `short`; `IsBalcon`/`IsFront` nullable | `int`, не nullable |
| `GuestOrder` | `AppNumb` `short?`, `Guest` `int?`, `RealisedBy` не nullable | `int`, `int`, `string?` |
| `Cleaning`, `Client` | даты nullable, `GuestCount` `short?` | не nullable |

API-эндпоинты не трогают `bookings`, `cleaning`, `hotel_wifi_settings` напрямую, но при удалении клиента/номера EF может подгружать связи. Типы `short` против `int4` в БД — потенциальная ошибка чтения в Npgsql. **Рекомендация:** пересоздать scaffold API или вынести модели и `HotelDbContext` в общую библиотеку классов, на которую ссылаются оба проекта.

---

## 6. Функциональность MVC — карта маршрутов

| Раздел | Маршрут | Метод | Что делает | View / ViewModel |
|---|---|---|---|---|
| Главная | `Home/Index` | GET | выбор рабочего пространства | `Home/Index` |
| | `Home/Privacy`, `Home/Error` | GET | шаблонные страницы | |
| **Номера** | `/`, `Apartment/ApartmentList` | GET | карточки всех номеров (готов / не готов) | `List<Apartment>` |
| | `Apartment/ApartmentCreate` | GET | форма создания | `ApartmentCreateViewModel` |
| | `Apartment/Create` | POST | создание (номер 100–999, комнат 1–3, этаж 0–6, цена > 0); `IsReady = true`, `IsBalcon` не задаётся; при ошибке — снова форма `ApartmentCreate` | → `ApartmentList` |
| | `Apartment/ApartmentDetails/{id}` | GET | карточка + форма правки | `ApartmentEditViewModel` |
| | `Apartment/EditApartment` | POST | меняет только `AppNumber` и `IsReady` (через `ExecuteUpdateAsync`); проверка уникальности и запрет смены номера при связанных записях | → `ApartmentDetails` |
| **Клиенты** | `client/list` | GET | только `reg_status = 'registred'`, сортировка по имени | `List<Client>` |
| | `Client/Register` | GET/POST | регистрация; проверяется уникальность телефона | `RegisterViewModel` |
| | `Client/ClientDetails/{id}` | GET | карточка + форма правки | `Client` (сущность) |
| | `Client/EditClient` | POST | `Update` всей сущности из формы | → `ClientList` |
| | `Client/Index` | GET | view не существует | — |
| **Заказы гостей** | `GuestOrder/GuestOrders` | GET | все заказы с гостем и номером, новые сверху; счётчики и бейджи по статусу без учёта регистра (`new` = `New`) | `List<GuestOrder>` |
| | `GuestOrder/Create` | GET/POST | заказ: гость и номер выбираются из выпадающих списков (все клиенты «имя · телефон», все номера), описание 2–300 символов; гости **не создаются автоматически** (ссылка на `Client/Register`); статус `New`; anti-forgery | `NewGuestOrderViewModel`, view `NewOrder` |
| | `GuestOrder/GuestOrderDetails/{id}` | GET | карточка + форма статуса/исполнителя | `GuestOrderEditViewModel` |
| | `GuestOrder/UpdateGuestOrder` | POST | меняет только `OrderStatus`, `RealisedBy`, `UpdatedAt` | → `GuestOrderDetails` |
| **Уборка** | `Cleaning/Index` | GET | список уборок по номеру | `CleaningListItemViewModel`, view `CleaningList` |
| | `Cleaning/Details/{id}` | GET | карточка | `CleaningDetailsViewModel` |
| | `Cleaning/Create` | GET/POST | в выпадающем списке только номера без уборки | `CleaningFormViewModel`, view `CleaningCreate` |
| | `Cleaning/Edit/{id}` | GET/POST | правка номера, статуса, исполнителя | `CleaningFormViewModel`, view `CleaningEdit` |
| **Wi-Fi** | `HotelWifiSettings/WifiSettings` | GET | список сетей (пароли видны открыто) | view `HotelWifiSettings` |
| | `HotelWifiSettings/AddWifi` | GET/POST | добавление сети к номеру из списка | `HotelWifiSettingsViewModel` |
| | `HotelWifiSettings/EditWifi/{id}` | GET/POST | смена имени/пароля | `EditWifiViewModel` |
| **Бронирования** | `Booking/Index?year=&month=` | GET | шахматка месяца (номера × дни), см. раздел 6.1. Адрес `/Booking` без `/Index` даёт 404 из-за маршрута по умолчанию | `BookingCalendarViewModel` |
| | `Booking/Details/{id}` | GET | partial `_BookingDetails` для всплывающего окна: бронь + гость | `BookingDetailsViewModel` |
| | `Booking/Create?appNumb=&start=` | GET/POST | форма новой брони (параметры подставляются кликом по ячейке) | `BookingFormViewModel`, view `BookingForm` |
| | `Booking/Edit/{id}` | GET/POST | та же форма в режиме правки; для завершённой брони кнопка заблокирована | `BookingFormViewModel`, view `BookingForm` |
| | `Booking/Move` | POST JSON | сохранение перетаскивания: `{id, appNumb, bookingStart, bookingEnd}` (даты `yyyy-MM-dd`), токен в заголовке `RequestVerificationToken`; 200 / 400 `{message}` / 404 | `BookingMoveRequest` |
| | `Booking/Delete/{id}` | POST | удаление (подтверждение `confirm()` в окне деталей) | → `Index` месяца брони |

Удаление в MVC реализовано только для бронирований.

Навбар (`_Layout.cshtml`): ApartmentList · Bookings · Client List · Guest Orders · Cleaning · Wifi Settings.

### 6.1. Бронирования — устройство и правила (реализовано 20.12.2026)

Спецификация согласована с пользователем. Её решения:
- **Шахматка** — календарный месяц: строки — номера, столбцы — дни, навигация «← / Сегодня / →». Бронь занимает ночи `[booking_start, booking_end)`; хранятся даты с полуночью, время не показывается.
- **Плашка:** имя гостя + «N н.». Цвет по времени: будущая — зелёная, текущая — синяя, завершённая (`end <= today`) — серая, без гостя — штриховка. Брони через границу месяца обрезаются, обрезанный край помечен стрелкой (без ручки растягивания).
- **Мышь** (Pointer Events, свой JS): сдвиг по датам, перенос на строку другого номера, растягивание левого/правого края. Перетаскивание только в пределах показанного месяца (минимум одна ночь остаётся видимой); перенос в другой месяц — через форму. После успешного сохранения страница перезагружается с сохранением прокрутки; при отказе плашка возвращается и показывается сообщение.
- **Создание:** кнопка «+ Новая бронь» и клик по пустой ячейке будущего дня готового номера (подставляет номер и дату заезда).
- **Детали:** клик по плашке открывает `<dialog>` с данными брони и гостя, ссылкой на карточку клиента, кнопками «Редактировать» и «Удалить».
- `AmountNights` всегда считается сервером из дат; `CreatedAt` ставится при создании, `UpdatedAt` — при каждом изменении.

Правила проверяет `BookingController.ValidateAsync` одинаково для формы и для `Move`:
1. Завершённую бронь (`booking_end < today`) изменить нельзя, но удалить можно.
2. Выезд позже заезда; не более 365 ночей (`amount_nights` — smallint).
3. Заезд не в прошлом. Исключение — уже начавшаяся бронь, у которой дата заезда не меняется: её можно продлить, сократить и перенести в другой номер.
4. Выезд не в прошлом (`>= today`).
5. Номер существует; новая бронь или перенос возможны только в готовый номер (`IsReady`). Если бронь остаётся в своём номере, правило не применяется.
6. Гость, если указан, существует. Бронь без гостя разрешена.
7. Нет пересечения с другими бронями того же номера (`a.start < b.end && b.start < a.end`): выезд одного гостя может совпадать с заездом другого.

Ограничения реализации: проверка пересечений выполняется только в приложении. Два одновременных сохранения теоретически могут создать пересечение; защита на уровне БД (exclusion constraint) не добавлялась. API бронирования не поддерживает, его модель `Booking` устарела (раздел 5).

Неиспользуемые ViewModels: `ApartmentViewModel` (старая), `AppartDetailPreview` (заготовка комбинированной карточки номера; даёт 3 предупреждения CS8618).

---

## 7. API — эндпоинты

Префикс `api/` задан у `ApartmentController` и `ClientController`. **У `OrderController` атрибута `[Route]` нет — его маршруты без `api/`.**

| Метод | Маршрут | Действие |
|---|---|---|
| GET | `/api/view/apartments` | все номера |
| GET | `/api/view/apartment={id}` | номер по `id` |
| PATCH | `/api/edit/apartment={id}` | частичная правка: `AppNumber`, `Price`, `Rooms` (`ApartmentEditDto`) |
| DELETE | `/api/delete/apartment={id}` | **не удаляет**, а ставит `IsReady = false` («блокировка») → 204 |
| GET | `/api/view/clients` | все клиенты |
| GET | `/api/view/client={id}` | **сломан**: ищет номер вместо клиента и возвращает пустой 200 |
| POST | `/api/create/client` | создание; 409 при занятых email/телефоне; `reg_status` = default `'unregistred'` → такой клиент не виден в MVC-списке |
| PATCH | `/api/edit/client={id}` | частичная правка (`EditClientDto`) |
| DELETE | `/api/delete/client={id}` | физическое удаление → 200 `true` |
| GET | `/view/orders` | все заказы |
| GET | `/view/order={id}` | заказ по `id` |
| POST | `/create/order` | создание (`ClientId`, `AppNumb`, `Description`); существование клиента/номера не проверяется |
| PATCH | `/edit/order={id}&status={status}` | смена статуса без валидации значения |

Документация: `http://localhost:5247/scalar/v1`, `http://localhost:5247/openapi/v1.json` (Development).

---

## 8. Локальный запуск, конфигурация и бэкапы

```bash
dotnet build WebHotelSystem.sln
dotnet run --project WebHotelSystem/WebHotelSystem.csproj        # http://localhost:5066
dotnet run --project WebHotelSystem.API/WebHotelSystem.API.csproj # http://localhost:5247
```

- Строка подключения — `ConnectionStrings:DefaultConnection` в `appsettings.json` каждого проекта (PostgreSQL на `localhost:5432`, общая база). **В обоих `appsettings.json` закоммичен пароль БД** — рекомендуется вынести в `dotnet user-secrets` или переменные окружения.
- Перед запуском нужна база с готовой схемой (миграций нет).
- Состояние сборки на 20.12.2026: оба проекта собираются, 0 ошибок. MVC — 4 предупреждения (CS8618 ×3 в `AppartDetailPreview.cs`, CS8602 в `HotelWifiSettingsController.cs:81`). API — `Tewf.cs` (CS8981) и **NU1903: транзитивный `Microsoft.OpenApi` 2.0.0 с известной уязвимостью высокой критичности** — обновить `Microsoft.AspNetCore.OpenApi`.

Бэкапы (`scripts/`, не в Git): `pg_dump`/`pg_restore`, параметры через `PGHOST`, `PGPORT`, `PGDATABASE`, `PGUSER`.

- Создание: `bash scripts/backup-database.sh` → архив в `backups/` (исключён из Git).
- Восстановление: `bash scripts/restore-database.sh "backups/<имя>.dump"` — сверяет имя базы с архивом, делает страховочную копию, требует ввести имя базы. Полностью заменяет базу; приложения перед этим остановить.
- Реальное восстановление на базе проекта ещё не выполнялось.

---

## 9. Известные дефекты и технический долг (статический анализ 20.12.2026)

Найдено чтением кода; в браузере и на базе не воспроизводилось. Отсортировано по важности.

### Ошибки, ведущие к падению или неверным данным

- [x] ~~**`ApartmentController.Create` (POST)** при ошибке вызывал `View(model)` → несуществующий `Create.cshtml`.~~ Исправлено 20.12.2026 (журнал п. 12).
- [x] ~~**`GuestOrderController.Create` (POST)** создавал гостя с пустыми email/телефоном → 500 на втором таком госте; поиск по имени склеивал однофамильцев.~~ Исправлено 20.12.2026: выбор гостя из списка.
- [x] ~~**`NewGuestOrderViewModel`**: лимиты длины больше, чем в БД.~~ Исправлено 20.12.2026: поле имени удалено, описание ограничено 300.
- [x] ~~**Счётчик «Новые» в `GuestOrders.cshtml`** не учитывал статус `"new"`.~~ Исправлено 20.12.2026: сравнение без учёта регистра, MVC пишет `New`.
- [ ] **`HotelWifiSettingsController.EditWifi` (GET)**: нет проверки на `null` → NRE для несуществующего `id` (CS8602). POST при не найденной записи возвращает `View()` без модели; не обновляет `UpdatedAt`; нет `[ValidateAntiForgeryToken]`.
- [ ] **`HotelWifiSettingsController.AddWifi`**: не проверяет уникальность `wifi_name`/`wifi_password` → 500 при дубле; нет DataAnnotations (пустые строки уходят в БД).
- [ ] **`ClientController.Register`**: не проверяет уникальность email → 500; ошибка телефона добавлена с ключом `"Phone number"` (не совпадает с полем `PhoneNumber`, у поля не отображается); нет `[ValidateAntiForgeryToken]`.
- [ ] **`ClientController.EditClient`**: привязывает сущность `Client` целиком (overposting: `RegStatus`, `CreatedAt` берутся из скрытых полей), не проверяет `ModelState` и уникальность, нет антифорджери-проверки.
- [ ] **API `GET /api/view/client={id}`** вызывает `GetApartmentInfoById` и возвращает `Ok()` без тела.
- [ ] **API `OrderController`** без префикса `api/` — несогласованность маршрутов.
- [ ] **API модели/контекст устарели** (раздел 5).

### Техдолг и качество

- [x] ~~Нет реализации бронирований.~~ Реализовано 20.12.2026 (раздел 6.1).
- [ ] Нет удаления сущностей в MVC (кроме бронирований); в API «удаление» номера — это блокировка.
- [ ] Пересечения броней не защищены на уровне БД (гонка при одновременном сохранении).
- [ ] Пароли Wi-Fi хранятся и показываются открыто; UNIQUE на пароль — странное ограничение (двум номерам нельзя дать одинаковый пароль).
- [ ] `DateTime.Now` в колонках `timestamp without time zone` — локальное время сервера; при переносе на другой сервер возможны сдвиги.
- [ ] Нет аутентификации/ролей: «Администрация» и «Клининг» на главной — только ссылки.
- [ ] Нет тестов, нет миграций (схема воспроизводится только из бэкапа).
- [ ] Модели продублированы в двух проектах.
- [ ] Мусор и заготовки: `WebHotelSystem.API/Tewf.cs`, `.http` с `/weatherforecast`, неиспользуемые `ApartmentViewModel`, `AppartDetailPreview`, `Client/Index` без view, комментарии про ветки в конце `Program.cs`, неиспользуемые `using` в `WebHotelService.cs` (`JSInterop`, `JavaScript`, `OpenApi`).
- [ ] `_Layout.cshtml` подключает `css/apartmentStyle.css` относительным путём (без `~/`) и несуществующий `~/WebHotelSystem.apartmentStyle.css`.
- [ ] `ApartmentList.cshtml` выводит `DateTime.Now.Date` с временем `00:00:00`.
- [ ] Ветка `master` сильно отстаёт от `feature`.
- [ ] Уязвимый транзитивный пакет `Microsoft.OpenApi` 2.0.0 в API (NU1903).

---

## 10. Чек-лист выполненных задач

- [x] Добавлено англоязычное руководство `README.md` с описанием приложений, технологического стека, настройки и запуска.
- [x] Добавлено русскоязычное руководство `README.ru.md`; настроена навигация между языковыми версиями.
- [x] Добавлены скрипты PostgreSQL-бэкапа и восстановления; инструкции добавлены в оба README, каталог `backups/` исключён из Git.
- [x] Проверены Bash-синтаксис скриптов и безопасные отказы при отсутствующей конфигурации, системной базе, неверном архиве и отсутствии аргумента восстановления.
- [x] Создан этот файл контекста, чек-листа и журнала.
- [x] Реализовано редактирование апартамента: валидация полей, проверка уникальности номера, безопасное обновление статуса и защита связанных записей; сборка MVC-проекта успешна.
- [x] Подготовлена краткая инструкция для ручной проверки карточки апартамента и `EditApartment`; шаги сверены с контроллером, view model и Razor Views. Проверки на тестовой базе не выполнялись.
- [x] Исправлена карточка деталей заказа гостя: оформление приведено к стилю списка, форма ограничена статусом и исполнителем, сервер валидирует запрос и обновляет эти поля вместе с датой изменения; MVC-проект собран успешно.
- [x] Подготовлен отдельный блок Cleaning с подтверждённым исходным состоянием, согласованным объёмом и планом первых работ.
- [x] Реализован Cleaning CRUD без удаления: список, просмотр, создание и редактирование с проверкой апартамента/уникальности, серверной валидацией и защитой POST; MVC-сборка прошла.
- [x] В общую панель навигации добавлена ссылка `Cleaning` на `Cleaning/Index`; MVC-сборка прошла с 0 ошибками и 4 предупреждениями в существующих файлах, `git diff --check` прошёл. Браузерный запуск не выполнялся.
- [x] Проведён полный статический анализ обоих проектов; контекст расширен архитектурой, схемой БД, картой маршрутов MVC и API, расхождениями моделей и списком дефектов.
- [x] Исправлены дефекты MVC: падение формы создания номера при ошибке, 500 при создании заявки для нового гостя (теперь выбор гостя и номера из списков), счётчик/бейдж статуса «New» в списке заявок. API не менялся.
- [x] Реализованы бронирования: шахматка месяца, перетаскивание/растягивание/перенос между номерами, форма создания и редактирования, окно деталей с гостем, удаление; колонка `bookings.created_at`. Серверные правила и UI проверены на локальной БД.

### Изменения, требующие отдельной проверки

Старая заготовка `Views/Bookings/CreateBooking.cshtml` и пустой `wwwroot/css/bookingcreate.css` удалены 20.12.2026 по согласованию с пользователем: их заменила реализация бронирований (`Views/Booking/`, `bookings.css`).

---

## 11. Журнал обновлений

Хронология составлена по доступной истории задач. Даты ранних пунктов не зафиксированы; ориентиры по коммитам: `14126c0 pre AI version` (28.11.2026), `9f0d12e` (02.12.2026), `6420aa1` (05.12.2026), `01d590e after ai` (20.12.2026).

1. Добавлен `README.md` на английском: описание проекта, настройка и локальный запуск двух приложений.
2. Добавлен `README.ru.md` и ссылки для перехода между языковыми версиями.
3. Добавлены скрипты резервного копирования и восстановления PostgreSQL, правила исключения архива из Git и инструкции в обоих README. Проверены синтаксис Bash и проверки некорректных входных данных; восстановление на реальной базе не запускалось.
4. Создан `WEBHOTEL_PROJECT_CONTEXT.md` с подтверждённым контекстом, чек-листом, журналом и заметкой о пользовательских изменениях.
5. Реализован `EditApartment` в MVC: форма использует отдельную view model, проверяет трёхзначный уникальный номер, обновляет только разрешённые поля и не позволяет менять `AppNumber`, если на него ссылаются бронирования, уборка, заказы или настройки Wi‑Fi. `dotnet build WebHotelSystem/WebHotelSystem.csproj` завершился успешно (0 ошибок, 4 предупреждения в других существующих файлах); реальная запись в БД не проверялась.
6. Подготовлена компактная русскоязычная инструкция проверки `ApartmentDetails`/`EditApartment` без отдельного файла. Сверены переход из списка, статусы формы, диапазон и уникальность номера, а также блокировка смены номера при связанных записях; тесты и операции с базой не запускались.
7. Исправлена `GuestOrderDetails`: убрана ссылка на отсутствующий `guestorderdetails.css`, исправлена опечатка `classs`, удалена отправка навигационных сущностей и скрытых данных заказа, для редактирования добавлена отдельная `GuestOrderEditViewModel`. GET загружает имя гостя; форма использует стили `guestorders.css` и `apartmentdetails.css`, поддерживает все статусы списка, а защищённый POST проверяет статус и длину имени исполнителя, меняет только `OrderStatus`, `RealisedBy` и `UpdatedAt`, включая нормализацию ранее созданного значения `new`. `dotnet build WebHotelSystem/WebHotelSystem.csproj` прошёл (0 ошибок, 4 предупреждения в других файлах); проверка браузером и сохранение в БД не выполнялись.
8. Добавлен отдельный блок плана Cleaning. Поля и ограничения сверены с `Cleaning.cs` и MVC `HotelDbContext`, связь с апартаментом — с конфигурацией EF Core, маршрут — с `Home/Index.cshtml`, исходная заглушка — с `CleaningList.cshtml`; визуальный ориентир — `ApartmentList.cshtml` и `apartmentStyle.css`. На этом этапе реализация MVC, сборка, тесты, миграции и операции с БД не выполнялись.
9. Реализован Cleaning CRUD в MVC: добавлены `CleaningController`, ViewModels и представления списка/деталей/создания/редактирования. POST валидирует существование апартамента, уникальность `AppNumb`, статус и длину исполнителя, защищён anti-forgery; даты задаются/обновляются на сервере. Статус оставлен свободным текстом до 32 символов, удаление и изменения модели/схемы не добавлялись. `dotnet build WebHotelSystem/WebHotelSystem.csproj` прошёл с 0 ошибками и 4 предупреждениями в других существующих файлах; `git diff --check` прошёл. Браузерная проверка, тесты, миграции и операции с БД не выполнялись.
10. В `Views/Shared/_Layout.cshtml` добавлена ссылка `Cleaning` на `Cleaning/Index` в общую панель навигации. `dotnet build WebHotelSystem/WebHotelSystem.csproj` завершился с 0 ошибками и 4 предупреждениями в `AppartDetailPreview.cs` и `HotelWifiSettingsController.cs`; `git diff --check` прошёл. Браузерная проверка не выполнялась.
11. **20.12.2026** — полный анализ проекта, файл переработан до версии 7: добавлены разделы об архитектуре и паттернах (3), схеме БД (4), расхождении моделей MVC/API (5), карте маршрутов MVC (6), эндпоинтах API (7), запуске и конфигурации (8), дефектах и техдолге (9). Проверено: прочитаны все контроллеры, модели, ViewModels, `HotelDbContext` обоих проектов, сервис и DTO API, ключевые представления, README и скрипты; `dotnet build` для обоих проектов — 0 ошибок (MVC 4 предупреждения, API 3 предупреждения, включая NU1903). Код не менялся; браузерная проверка и запросы к БД не выполнялись, поэтому дефекты раздела 9 не воспроизводились.

12. **20.12.2026** — исправлены три дефекта MVC (API не трогали по решению пользователя):
    - `ApartmentController.Create` (POST) при ошибке валидации/дубле номера возвращает `View(nameof(ApartmentCreate), model)`.
    - Новая заявка гостя: по решению пользователя гость выбирается из выпадающего списка (все клиенты, «имя · телефон»), номер — из списка номеров; автосоздание гостя с пустыми email/телефоном удалено, рядом ссылка на регистрацию. `NewGuestOrderViewModel` теперь `ClientId`, `AppNumb`, `Description` (2–300, как в БД) + списки опций; POST проверяет существование гостя и номера, добавлен `[ValidateAntiForgeryToken]`, статус создаётся как `New`. В `registercss.css` стили полей распространены на `select`.
    - `GuestOrders.cshtml`: счётчики и бейдж статуса через локальную `NormalizeStatus` (без учёта регистра), поэтому старые и API-заказы со статусом `new` считаются «Новыми».
    - Проверка: `dotnet build WebHotelSystem/WebHotelSystem.csproj` — 0 ошибок, 4 прежних предупреждения. Приложение запускалось на локальной БД; проверены HTTP-запросами только пути без записи в БД: список заявок и форма новой заявки (200, списки заполнены); POST создания номера с неверным и с занятым номером → 200 с ошибкой у поля; POST заявки без выбора / с несуществующим гостем → 200 с ошибками; POST без anti-forgery токена → 400. Успешное создание номера и заявки не выполнялось (чтобы не писать в БД); счётчик для статуса `new` на реальных данных не проверен — в базе была одна заявка со статусом `Completed`. Визуально в браузере не смотрели.
13. **20.12.2026** — реализованы бронирования по согласованной с пользователем спецификации (раздел 6.1).
    - БД: сделан бэкап `backups/web_hotel_system_20261220_153400_51218.dump`, применён `scripts/add-bookings-created-at.sql` (колонка `bookings.created_at`); `CreatedAt` добавлен в `Models/Booking.cs` и `HotelDbContext` точечно, без пересоздания scaffold.
    - Добавлены `BookingController`, ViewModels `BookingCalendarViewModel`, `BookingFormViewModel`, `BookingDetailsViewModel`, `BookingMoveRequest`, представления `Views/Booking/Index.cshtml`, `BookingForm.cshtml`, `_BookingDetails.cshtml`, стили `wwwroot/css/bookings.css`, скрипт `wwwroot/js/bookings.js`; ссылка «Bookings» в навбаре. Удалены `Views/Bookings/CreateBooking.cshtml` и `wwwroot/css/bookingcreate.css`.
    - Проверка: `dotnet build` — 0 ошибок, 4 прежних предупреждения. На локальной БД HTTP-запросами проверены: создание (валидное, пересечение, соседняя бронь «выезд = заезд», заезд в прошлом, неготовый номер, выезд ≤ заезд, бронь через границу месяцев, POST без токена → 400); `Move` (пересечение, неготовый номер, успешный сдвиг, текущая бронь: продление с конфликтом, смена заезда в прошлое, выезд в прошлое, успешное сокращение; завершённая бронь; несуществующая; без токена); окно деталей (с гостем, без гостя, завершённая, 404); редактирование; удаление; отрисовка шахматки (классы состояний, обрезка на границе декабря/января, некорректный месяц → текущий). В headless Chrome (DevTools Protocol) проверены: загрузка без JS-ошибок, открытие/закрытие окна по клику, сдвиг плашки на 2 дня с сохранением, отказ при наложении (сообщение + возврат плашки), отказ при переносе на неготовый номер, растягивание правого края, неподвижность завершённой брони, клик по пустой ячейке → форма с номером и датами, пересчёт ночей в форме; скриншоты просмотрены. Тестовые брони после проверки удалены, таблица `bookings` снова пустая. Не проверялось: работа на сенсорных экранах, мобильная ширина, браузеры кроме Chrome.

---

## 12. Как обновлять файл

1. После выполнения и проверки пользовательской задачи отметить её в чек-листе (раздел 10), а исправленный дефект — в разделе 9.
2. Добавить в журнал (раздел 11) короткий пункт с результатом и фактической проверкой; отдельно указать, если важная проверка не выполнялась.
3. Обновлять разделы 3–8 только при подтверждённых изменениях кода или схемы. Не удалять отметки и записи без причины.
4. Перед любой следующей работой сверить этот контекст с исходниками и Git-изменениями.

# EduPractice2

Учебная практика: десктопное приложение на **Avalonia (.NET 8)** + **PostgreSQL**.

Репозиторий: https://github.com/Frogot102/EduPractice2

---

## Что нужно установить

| Компонент | Версия |
|-----------|--------|
| [.NET SDK](https://dotnet.microsoft.com/download) | 8.0+ |
| [PostgreSQL](https://www.postgresql.org/download/) | 14+ |
| [Python](https://www.python.org/downloads/) | 3.10+ (для скриптов БД) |

IDE: **Rider**, **Visual Studio 2022** или **VS Code** с расширением C#.

---

## После клонирования репозитория

### 1. Клонировать проект

```bash
git clone https://github.com/Frogot102/EduPractice2.git
cd EduPractice2
```

### 2. Настроить PostgreSQL

Запомните пароль пользователя `postgres`, заданный при установке PostgreSQL.

Убедитесь, что служба PostgreSQL запущена (порт **5432**).

### 3. Создать базу и демо-данные

**Вариант A — PowerShell (Windows):**

```powershell
cd EduPractice2
.\setup.ps1 -PgPassword "ВАШ_ПАРОЛЬ_POSTGRES"
```

**Вариант B — вручную:**

```bash
pip install -r sql/requirements.txt

# Linux/macOS / Git Bash:
export PGPASSWORD="ВАШ_ПАРОЛЬ_POSTGRES"
export PGHOST=localhost
export PGUSER=postgres

python sql/run_setup.py
```

Скрипт создаёт базу **`EducationPracticeCompany`**, таблицы, пользователей, материалы/заказы и **чертежи цехов** (из папки `sql/workshop_data/`). Отдельная база `BaseForYchebka` **не нужна**.

Подробнее про SQL: [sql/README.md](sql/README.md).

### 4. Указать пароль в приложении

Откройте `EduPractice2/App.axaml.cs` и измените строку подключения:

```csharp
var connectionString = "Host=localhost;Port=5432;Database=EducationPracticeCompany;Username=postgres;Password=ВАШ_ПАРОЛЬ;";
```

### 5. Собрать и запустить

```bash
dotnet restore EduPractice2.sln
dotnet run --project EduPractice2/EduPractice2.csproj
```

Или откройте `EduPractice2.sln` в Rider/Visual Studio и нажмите **Run**.

Перед повторной сборкой **закройте** запущенное приложение (иначе файл `.dll` будет занят).

---

## Демо-вход в систему

| Роль | Логин | Пароль |
|------|-------|--------|
| Заказчик | `loginDExzi2018` | `{+1T1M` |
| Менеджер | `loginDEepk2018` | `VZ&Ak7` |
| Директор | `loginDEsar2018` | `2M2IQH` |
| Мастер | `loginDEjhb2018` | `PNvt8N` |
| Конструктор | `loginDEuxd2018` | `*PI3KN` |

---

## Возможности по ролям (сессии 1–3)

- **Заказчик** — заказы, регистрация, загрузка чертежей к заказу  
- **Менеджер** — приём/отклонение заказов, склад, планирование производства (Ганта), отчёт  
- **Конструктор** — расчёт стоимости и сроков, спецификации  
- **Мастер** — производство, контроль качества, спецификации  
- **Директор** — сотрудники, материалы, комплектующие, склад, **планировка цехов** (чертежи + значки)

Иконки планировки лежат в `EduPractice2/WorkshopAssets/icons/`.

---

## Структура проекта

```
EduPractice2/
├── EduPractice2.sln
├── setup.ps1                 # настройка БД (Windows)
├── README.md
├── sql/
│   ├── 01_schema.sql         # схема БД
│   ├── 02_seed_demo.sql      # демо-пользователи и справочники
│   ├── run_setup.py          # полная установка БД
│   ├── import_workshop_plans.py
│   └── workshop_data/        # чертежи цехов (PNG) + manifest.json
└── EduPractice2/             # исходники Avalonia (MVVM)
```

---

## Частые проблемы

| Проблема | Решение |
|----------|---------|
| `connection refused` | Запустите PostgreSQL, проверьте порт 5432 |
| `password authentication failed` | Пароль в `setup.ps1` / `PGPASSWORD` и в `App.axaml.cs` должны совпадать |
| Пустая планировка цехов | Выполните `python sql/import_workshop_plans.py` |
| Ошибка сборки MSB3027 | Закройте запущенный `EduPractice2.exe` |
| `psycopg2` не найден | `pip install -r sql/requirements.txt` |

---

## Пересоздать базу с нуля

```sql
-- в psql или pgAdmin:
DROP DATABASE IF EXISTS "EducationPracticeCompany";
```

Затем снова: `python sql/run_setup.py` (или `.\setup.ps1`).

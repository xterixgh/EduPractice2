# База данных EduPractice2

База: **`EducationPracticeCompany`**  
СУБД: **PostgreSQL**

---

## Быстрая установка

```bash
pip install -r sql/requirements.txt

# задайте пароль postgres:
# Windows PowerShell:
$env:PGPASSWORD = "ваш_пароль"

python sql/run_setup.py
```

Или из корня репозитория: `.\setup.ps1 -PgPassword "ваш_пароль"`

---

## Что делают скрипты

| Файл | Назначение |
|------|------------|
| `01_schema.sql` | Таблицы, связи, индексы |
| `02_seed_demo.sql` | Роли, пользователи (BCrypt), материалы, продукты, цеха-заглушки |
| `run_setup.py` | Создаёт БД, применяет SQL, загружает планы цехов |
| `import_workshop_plans.py` | Только чертежи и значки из `workshop_data/` |
| `import_workshops_from_base.py` | *Опционально*: копия из `BaseForYchebka`, если она есть у вас локально |

Папка **`workshop_data/`** уже содержит 5 PNG-чертежей и `plan_items.json` — для сдачи проекта **достаточно** `run_setup.py`.

---

## Переменные окружения

| Переменная | По умолчанию |
|------------|--------------|
| `PGHOST` | `localhost` |
| `PGPORT` | `5432` |
| `PGUSER` | `postgres` |
| `PGPASSWORD` | `postgres` |
| `PGDATABASE` | `EducationPracticeCompany` |

---

## Демо-вход

| Роль | Логин | Пароль |
|------|-------|--------|
| Заказчик | loginDExzi2018 | {+1T1M |
| Менеджер | loginDEepk2018 | VZ&Ak7 |
| Директор | loginDEsar2018 | 2M2IQH |
| Мастер | loginDEjhb2018 | PNvt8N |
| Конструктор | loginDEuxd2018 | *PI3KN |

Пароли в БД хранятся как **BCrypt-хеш**.

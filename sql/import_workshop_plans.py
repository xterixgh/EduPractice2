#!/usr/bin/env python3
"""Загружает чертежи цехов и расстановку значков из sql/workshop_data/ (без BaseForYchebka)."""
import json
import os
import pathlib
import sys

try:
    import psycopg2
except ImportError:
    print("Установите зависимость: pip install psycopg2-binary")
    sys.exit(1)

PG_HOST = os.environ.get("PGHOST", "localhost")
PG_PORT = int(os.environ.get("PGPORT", "5432"))
PG_USER = os.environ.get("PGUSER", "postgres")
PG_PASSWORD = os.environ.get("PGPASSWORD", "postgres")
TARGET_DB = os.environ.get("PGDATABASE", "EducationPracticeCompany")

SQL_DIR = pathlib.Path(__file__).resolve().parent
DATA_DIR = SQL_DIR / "workshop_data"
MANIFEST = DATA_DIR / "manifest.json"
PLAN_ITEMS = DATA_DIR / "plan_items.json"
PLANS_DIR = DATA_DIR / "plans"


def connect():
    return psycopg2.connect(
        host=PG_HOST, port=PG_PORT, user=PG_USER, password=PG_PASSWORD, dbname=TARGET_DB
    )


def main():
    if not MANIFEST.is_file():
        print(f"Не найден {MANIFEST}")
        sys.exit(1)

    manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    plan_items = json.loads(PLAN_ITEMS.read_text(encoding="utf-8")) if PLAN_ITEMS.is_file() else {}

    conn = connect()
    cur = conn.cursor()

    for entry in manifest:
        name = entry["workshop_name"]
        plan_path = PLANS_DIR / entry["plan_file"]
        if not plan_path.is_file():
            print(f"  Пропуск {name}: нет файла {plan_path.name}")
            continue

        data = plan_path.read_bytes()
        cur.execute(
            """
            INSERT INTO workshops (workshop_name, plan_image)
            VALUES (%s, %s)
            ON CONFLICT (workshop_name) DO UPDATE SET plan_image = EXCLUDED.plan_image
            """,
            (name, psycopg2.Binary(data)),
        )
        cur.execute("SELECT id_workshop FROM workshops WHERE workshop_name = %s", (name,))
        wid = cur.fetchone()[0]

        items = plan_items.get(name, [])
        cur.execute("DELETE FROM workshop_plan_items WHERE id_workshop = %s", (wid,))
        for item in items:
            cur.execute(
                """
                INSERT INTO workshop_plan_items (id_workshop, icon_type, pos_x, pos_y)
                VALUES (%s, %s, %s, %s)
                """,
                (wid, item["icon_type"], item["pos_x"], item["pos_y"]),
            )
        print(f"  {name}: план {len(data)} байт, значков {len(items)}")

    conn.commit()
    cur.close()
    conn.close()
    print(f"Готово: {len(manifest)} цехов в {TARGET_DB}")


if __name__ == "__main__":
    main()

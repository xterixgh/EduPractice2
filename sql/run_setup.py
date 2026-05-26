#!/usr/bin/env python3
"""Создаёт БД EducationPracticeCompany, схему, демо-данные и планы цехов."""
import os
import subprocess
import sys

try:
    import psycopg2
    from psycopg2 import sql
except ImportError:
    print("Установите зависимость: pip install psycopg2-binary")
    sys.exit(1)

PG_HOST = os.environ.get("PGHOST", "localhost")
PG_PORT = int(os.environ.get("PGPORT", "5432"))
PG_USER = os.environ.get("PGUSER", "postgres")
PG_PASSWORD = os.environ.get("PGPASSWORD", "postgres")
TARGET_DB = os.environ.get("PGDATABASE", "EducationPracticeCompany")
SOURCE_DB = "BaseForYchebka"
SQL_DIR = os.path.dirname(os.path.abspath(__file__))


def connect(dbname="postgres"):
    return psycopg2.connect(
        host=PG_HOST, port=PG_PORT, user=PG_USER, password=PG_PASSWORD, dbname=dbname
    )


def run_sql_file(conn, path):
    with open(path, encoding="utf-8") as f:
        conn.cursor().execute(f.read())
    conn.commit()
    print(f"OK: {os.path.basename(path)}")


def ensure_database():
    conn = connect("postgres")
    conn.autocommit = True
    cur = conn.cursor()
    cur.execute("SELECT 1 FROM pg_database WHERE datname = %s", (TARGET_DB,))
    if not cur.fetchone():
        cur.execute(sql.SQL("CREATE DATABASE {}").format(sql.Identifier(TARGET_DB)))
        print(f"Создана база {TARGET_DB}")
    else:
        print(f"База {TARGET_DB} уже существует")
    cur.close()
    conn.close()


def migrate_from_base(target_conn):
    try:
        src = connect(SOURCE_DB)
    except Exception as e:
        print(f"Пропуск миграции из {SOURCE_DB}: {e}")
        return False

    print(f"Дополнительные данные из {SOURCE_DB}...")
    src_cur = src.cursor()
    tgt = target_conn.cursor()

    src_cur.execute('SELECT "ProductName", "DimensionsText" FROM "Product"')
    for name, dim in src_cur.fetchall():
        tgt.execute(
            "INSERT INTO products (product_name, dimensions_text) VALUES (%s,%s) ON CONFLICT DO NOTHING",
            (name, dim or ""),
        )

    src_cur.execute('SELECT "SupplierName" FROM "Supplier"')
    for (name,) in src_cur.fetchall():
        tgt.execute(
            "INSERT INTO suppliers (supplier_name) VALUES (%s) ON CONFLICT (supplier_name) DO NOTHING",
            (name,),
        )

    src_cur.execute(
        '''SELECT "Article","MaterialName","UnitName","QuantityInStock","MaterialType","PurchasePrice"
           FROM "Material" LIMIT 200'''
    )
    for row in src_cur.fetchall():
        tgt.execute(
            """INSERT INTO materials (article,material_name,unit_name,quantity_in_stock,material_type,purchase_price)
               VALUES (%s,%s,%s,%s,%s,%s) ON CONFLICT (article) DO NOTHING""",
            row,
        )

    target_conn.commit()
    src.close()
    print("Доп. данные из BaseForYchebka загружены (если были).")
    return True


def main():
    ensure_database()
    conn = connect(TARGET_DB)
    run_sql_file(conn, os.path.join(SQL_DIR, "01_schema.sql"))
    run_sql_file(conn, os.path.join(SQL_DIR, "02_seed_demo.sql"))
    migrate_from_base(conn)
    conn.close()

    script = os.path.join(SQL_DIR, "import_workshop_plans.py")
    env = os.environ.copy()
    env.setdefault("PGHOST", PG_HOST)
    env.setdefault("PGPORT", str(PG_PORT))
    env.setdefault("PGUSER", PG_USER)
    env.setdefault("PGPASSWORD", PG_PASSWORD)
    env.setdefault("PGDATABASE", TARGET_DB)
    subprocess.run([sys.executable, script], check=True, env=env)
    print("Настройка БД завершена.")


if __name__ == "__main__":
    main()

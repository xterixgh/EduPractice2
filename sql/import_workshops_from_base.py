#!/usr/bin/env python3
"""Копирует планы цехов и (по возможности) иконки из BaseForYchebka / файлов проекта в EducationPracticeCompany."""
import os
import pathlib
import shutil
import sys

try:
    import psycopg2
except ImportError:
    print("pip install psycopg2-binary")
    sys.exit(1)

PG = dict(host="localhost", port=5432, user="postgres", password="Bill0405h/")
SOURCE_DB = "BaseForYchebka"
TARGET_DB = "EducationPracticeCompany"

ROOT = pathlib.Path(__file__).resolve().parents[1]
ASSETS = ROOT / "EduPractice2" / "WorkshopAssets"
ICONS_DST = ASSETS / "icons"
ICONS_SRC_CANDIDATES = [
    pathlib.Path(r"C:\Users\xteri\RiderProjects\YchebnayaPractika\_import_data\session2\icons"),
    pathlib.Path(r"C:\Users\xteri\RiderProjects\YchebnayaPractika\YchebnayaPractika\WorkshopAssets\icons"),
    pathlib.Path(r"C:\Users\xteri\RiderProjects\YchebnayaPractika\YchebnayaPractika\bin\Debug\net9.0\WorkshopAssets\icons"),
    pathlib.Path(r"C:\Users\xteri\RiderProjects\YchebnayaPractika\YchebnayaPractika\bin\Release\net9.0\WorkshopAssets\icons"),
]


def copy_icons():
    ICONS_DST.mkdir(parents=True, exist_ok=True)
    names = ["Equipment.png", "Exit.jpg", "FireExtinguisher.png", "FirstAid.png"]
    for src_root in ICONS_SRC_CANDIDATES:
        if not src_root.is_dir():
            continue
        copied = 0
        for name in names:
            src = src_root / name
            if src.is_file():
                shutil.copy2(src, ICONS_DST / name)
                copied += 1
        if copied:
            print(f"Icons copied from {src_root} ({copied} files)")
            return True
    print("Icons folder not found in known paths — copy manually to EduPractice2/WorkshopAssets/icons/")
    return False


def import_plans_from_base():
    src = psycopg2.connect(dbname=SOURCE_DB, **PG)
    tgt = psycopg2.connect(dbname=TARGET_DB, **PG)
    sc = src.cursor()
    tc = tgt.cursor()

    sc.execute('SELECT "WorkshopName", "PlanImage" FROM "Workshop"')
    rows = sc.fetchall()
    if not rows:
        print(f"No workshops in {SOURCE_DB}")
        src.close()
        tgt.close()
        return False

    for name, img in rows:
        tc.execute(
            """
            INSERT INTO workshops (workshop_name, plan_image)
            VALUES (%s, %s)
            ON CONFLICT (workshop_name) DO UPDATE SET plan_image = EXCLUDED.plan_image
            """,
            (name, psycopg2.Binary(img)),
        )
        # plan items by workshop name
        sc.execute('SELECT w."IdWorkshop" FROM "Workshop" w WHERE w."WorkshopName"=%s', (name,))
        wid_src = sc.fetchone()[0]
        sc.execute(
            'SELECT "IconType", "PosX", "PosY" FROM "WorkshopPlanItem" WHERE "IdWorkshop"=%s',
            (wid_src,),
        )
        items = sc.fetchall()
        tc.execute("SELECT id_workshop FROM workshops WHERE workshop_name=%s", (name,))
        wid_tgt = tc.fetchone()[0]
        tc.execute("DELETE FROM workshop_plan_items WHERE id_workshop=%s", (wid_tgt,))
        for icon_type, px, py in items:
            tc.execute(
                "INSERT INTO workshop_plan_items (id_workshop, icon_type, pos_x, pos_y) VALUES (%s,%s,%s,%s)",
                (wid_tgt, icon_type, px, py),
            )
        print(f"  {name}: image {len(img)} bytes, {len(items)} plan items")

    tgt.commit()
    src.close()
    tgt.close()
    print(f"Imported {len(rows)} workshop plans into {TARGET_DB}")
    return True


def main():
    copy_icons()
    if not import_plans_from_base():
        print("Trying _import_data/workshops PNG files...")
        wdir = pathlib.Path(r"C:\Users\xteri\RiderProjects\YchebnayaPractika\_import_data\session2\workshops")
        if not wdir.is_dir():
            print("Run import_workshops.py on YchebnayaPractika first, or ensure BaseForYchebka has Workshop data.")
            return
        conn = psycopg2.connect(dbname=TARGET_DB, **PG)
        cur = conn.cursor()
        for png in wdir.rglob("*.png"):
            data = png.read_bytes()
            name = png.stem
            cur.execute(
                """
                INSERT INTO workshops (workshop_name, plan_image) VALUES (%s,%s)
                ON CONFLICT (workshop_name) DO UPDATE SET plan_image = EXCLUDED.plan_image
                """,
                (name, psycopg2.Binary(data)),
            )
        conn.commit()
        conn.close()
        print("Imported from _import_data PNG files")


if __name__ == "__main__":
    main()

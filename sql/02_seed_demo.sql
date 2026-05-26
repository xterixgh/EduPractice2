-- Демо-данные EduPractice2 (BCrypt-пароли)
BEGIN;

INSERT INTO roles (name) VALUES
    ('Заказчик'),
    ('Менеджер'),
    ('Директор'),
    ('Мастер'),
    ('Конструктор')
ON CONFLICT (name) DO NOTHING;

-- Пароли: см. демо-таблицу в README (plain -> bcrypt в seed)
INSERT INTO users (login, password, role_id, full_name) VALUES
    ('loginDExzi2018', '$2a$11$ugch0buyhxX7dVXy03gtw.rdmYUQqJ47t9iDPqt/A81iya9Mtxq3G', (SELECT id_role FROM roles WHERE name='Заказчик'), 'Белоусов Антонин Яковович'),
    ('loginDEepk2018', '$2a$11$P34yuZ.GH4Ro2W.F81mYl.qSFaaFPNxDyFS.eh3x96xOObL.WQ8by', (SELECT id_role FROM roles WHERE name='Менеджер'), 'Петухов Гордей Серапионович'),
    ('loginDEsar2018', '$2a$11$g7Fto6anBIyQXWav3V.pyOvOUP9oUFXnPBgcfgJ.L5HnBAjMdw84K', (SELECT id_role FROM roles WHERE name='Директор'), 'Яковлев Ефим Ильяович'),
    ('loginDEjhb2018', '$2a$11$dNIx2JRms3i1D1OkXdXZX.H9YsMpQGSgue0KxZWk6I4Qgtek3PGO6', (SELECT id_role FROM roles WHERE name='Мастер'), 'Нестеров Виктор Юлианович'),
    ('loginDEuxd2018', '$2a$11$a1A7B8vLY6G5Mel8oXNoSuuqciAHClKorquRdi2l4lih1.QGly3Y6', (SELECT id_role FROM roles WHERE name='Конструктор'), 'Васильева Маргарита Валерьяновна')
ON CONFLICT (login) DO NOTHING;

INSERT INTO employees (id_user, birth_date, address, education, qualification, operations_list)
SELECT u.id_user, '1985-05-15', 'г. Москва', 'СПО', '6 разряд', 'Токарная, Фрезеровка'
FROM users u JOIN roles r ON u.role_id = r.id_role
WHERE u.login = 'loginDEsar2018'
ON CONFLICT (id_user) DO NOTHING;

INSERT INTO suppliers (supplier_name) VALUES
    ('ООО «МеталлСнаб»'),
    ('ЗАО «ТехКомплект»')
ON CONFLICT (supplier_name) DO NOTHING;

INSERT INTO materials (article, material_name, unit_name, quantity_in_stock, id_supplier, material_type, purchase_price, gost) VALUES
    ('MAT-001', 'Сталь листовая 3мм', 'кг', 5000, (SELECT id_supplier FROM suppliers WHERE supplier_name='ООО «МеталлСнаб»'), 'Металл', 120.50, 'ГОСТ 19903'),
    ('MAT-002', 'Краска промышленная', 'л', 200, (SELECT id_supplier FROM suppliers WHERE supplier_name='ЗАО «ТехКомплект»'), 'ЛКМ', 450.00, NULL),
    ('MAT-003', 'Болт М8', 'шт', 10000, (SELECT id_supplier FROM suppliers WHERE supplier_name='ЗАО «ТехКомплект»'), 'Крепёж', 5.20, NULL)
ON CONFLICT (article) DO NOTHING;

INSERT INTO components (article, component_name, component_type, unit_name, quantity_in_stock, id_supplier, purchase_price, weight_value) VALUES
    ('CMP-001', 'Редуктор RV-40', 'Механика', 'шт', 25, (SELECT id_supplier FROM suppliers WHERE supplier_name='ЗАО «ТехКомплект»'), 8500.00, 12.5),
    ('CMP-002', 'Подшипник 6205', 'Механика', 'шт', 500, (SELECT id_supplier FROM suppliers WHERE supplier_name='ЗАО «ТехКомплект»'), 320.00, 0.3)
ON CONFLICT (article) DO NOTHING;

INSERT INTO products (product_name, dimensions_text) VALUES
    ('Конвейер ленточный КЛ-500', 'Длина 5000 мм'),
    ('Конвейер ленточный КЛ-800', 'Длина 8000 мм'),
    ('Роликоприводная станция', 'Стандарт')
ON CONFLICT DO NOTHING;

INSERT INTO spec_materials (id_product, id_material, quantity_per_unit)
SELECT p.id_product, m.id_material, 50
FROM products p, materials m
WHERE p.product_name = 'Конвейер ленточный КЛ-500' AND m.article = 'MAT-001'
ON CONFLICT DO NOTHING;

INSERT INTO spec_components (id_product, id_component, quantity_per_unit)
SELECT p.id_product, c.id_component, 2
FROM products p, components c
WHERE p.product_name = 'Конвейер ленточный КЛ-500' AND c.article = 'CMP-001'
ON CONFLICT DO NOTHING;

INSERT INTO spec_operations (id_product, operation_name, operation_description, duration_hours, sort_order)
SELECT id_product, 'Сборка рамы', 'Сварка и сборка', 8, 1 FROM products WHERE product_name = 'Конвейер ленточный КЛ-500'
UNION ALL
SELECT id_product, 'Монтаж привода', 'Установка редуктора', 4, 2 FROM products WHERE product_name = 'Конвейер ленточный КЛ-500';

INSERT INTO equipment_types (type_name) VALUES ('Станок'), ('Конвейер') ON CONFLICT (type_name) DO NOTHING;

INSERT INTO workshops (workshop_name, plan_image)
VALUES ('Сборочный цех', NULL), ('Механический цех', NULL)
ON CONFLICT (workshop_name) DO NOTHING;

INSERT INTO equipment (inventory_number, id_equipment_type, equipment_name, id_workshop)
SELECT 'EQ-001', et.id_equipment_type, 'Токарный станок 1К62', w.id_workshop
FROM equipment_types et, workshops w
WHERE et.type_name = 'Станок' AND w.workshop_name = 'Механический цех'
ON CONFLICT (inventory_number) DO NOTHING;

COMMIT;

-- EduPractice2 — полная схема (сессии 1–3)
-- База: EducationPracticeCompany

BEGIN;

-- ========== Сессия 1 ==========
CREATE TABLE IF NOT EXISTS roles (
    id_role SERIAL PRIMARY KEY,
    name VARCHAR(50) NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS users (
    id_user SERIAL PRIMARY KEY,
    login VARCHAR(100) NOT NULL UNIQUE,
    password VARCHAR(255) NOT NULL,
    role_id INT NOT NULL REFERENCES roles(id_role),
    full_name VARCHAR(255),
    photo TEXT
);

CREATE TABLE IF NOT EXISTS employees (
    id_employee SERIAL PRIMARY KEY,
    id_user INT NOT NULL UNIQUE REFERENCES users(id_user) ON DELETE CASCADE,
    birth_date DATE NOT NULL,
    address TEXT,
    education VARCHAR(255),
    qualification VARCHAR(255),
    operations_list TEXT
);

-- ========== Справочники ==========
CREATE TABLE IF NOT EXISTS suppliers (
    id_supplier SERIAL PRIMARY KEY,
    supplier_name VARCHAR(255) NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS materials (
    id_material SERIAL PRIMARY KEY,
    article VARCHAR(100) NOT NULL UNIQUE,
    material_name VARCHAR(255) NOT NULL,
    unit_name VARCHAR(50) NOT NULL,
    quantity_in_stock NUMERIC(18,3) NOT NULL DEFAULT 0,
    id_supplier INT REFERENCES suppliers(id_supplier) ON DELETE SET NULL,
    material_type VARCHAR(100) NOT NULL,
    purchase_price NUMERIC(18,2) NOT NULL DEFAULT 0,
    gost VARCHAR(100),
    length_value NUMERIC(18,3),
    characteristic TEXT
);

CREATE TABLE IF NOT EXISTS components (
    id_component SERIAL PRIMARY KEY,
    article VARCHAR(100) NOT NULL UNIQUE,
    component_name VARCHAR(255) NOT NULL,
    component_type VARCHAR(100) NOT NULL,
    unit_name VARCHAR(50) NOT NULL,
    quantity_in_stock NUMERIC(18,3) NOT NULL DEFAULT 0,
    id_supplier INT REFERENCES suppliers(id_supplier) ON DELETE SET NULL,
    purchase_price NUMERIC(18,2) NOT NULL DEFAULT 0,
    weight_value NUMERIC(18,3)
);

CREATE TABLE IF NOT EXISTS products (
    id_product SERIAL PRIMARY KEY,
    product_name VARCHAR(255) NOT NULL,
    dimensions_text VARCHAR(255) NOT NULL DEFAULT ''
);

CREATE TABLE IF NOT EXISTS product_sizes (
    id_product_size SERIAL PRIMARY KEY,
    id_product INT NOT NULL REFERENCES products(id_product) ON DELETE CASCADE,
    size_name VARCHAR(100) NOT NULL,
    size_value NUMERIC(18,3) NOT NULL,
    unit_name VARCHAR(50) NOT NULL
);

-- ========== Заказы (сессия 2) ==========
CREATE TABLE IF NOT EXISTS orders (
    id_order SERIAL PRIMARY KEY,
    order_number VARCHAR(20) NOT NULL UNIQUE,
    order_date DATE NOT NULL DEFAULT CURRENT_DATE,
    order_name VARCHAR(255) NOT NULL,
    id_product INT NOT NULL REFERENCES products(id_product),
    id_customer_user INT NOT NULL REFERENCES users(id_user),
    id_manager_user INT REFERENCES users(id_user) ON DELETE SET NULL,
    order_cost NUMERIC(18,2),
    planned_finish_date DATE,
    status VARCHAR(50) NOT NULL DEFAULT 'Новый',
    reject_reason TEXT,
    product_description TEXT,
    order_quantity NUMERIC(18,3) NOT NULL DEFAULT 1
);

CREATE TABLE IF NOT EXISTS order_sizes (
    id_order_size SERIAL PRIMARY KEY,
    id_order INT NOT NULL REFERENCES orders(id_order) ON DELETE CASCADE,
    size_name VARCHAR(100) NOT NULL,
    size_value NUMERIC(18,3) NOT NULL,
    unit_name VARCHAR(50) NOT NULL
);

CREATE TABLE IF NOT EXISTS order_drawings (
    id_order_drawing SERIAL PRIMARY KEY,
    id_order INT NOT NULL REFERENCES orders(id_order) ON DELETE CASCADE,
    file_name VARCHAR(255) NOT NULL,
    file_data BYTEA NOT NULL
);

CREATE TABLE IF NOT EXISTS order_status_history (
    id_order_status_history SERIAL PRIMARY KEY,
    id_order INT NOT NULL REFERENCES orders(id_order) ON DELETE CASCADE,
    old_status VARCHAR(50),
    new_status VARCHAR(50) NOT NULL,
    changed_at TIMESTAMP NOT NULL DEFAULT NOW(),
    id_changed_by_user INT REFERENCES users(id_user) ON DELETE SET NULL
);

-- ========== Цеха, оборудование ==========
CREATE TABLE IF NOT EXISTS workshops (
    id_workshop SERIAL PRIMARY KEY,
    workshop_name VARCHAR(255) NOT NULL UNIQUE,
    plan_image BYTEA
);

CREATE TABLE IF NOT EXISTS workshop_plan_items (
    id_workshop_plan_item SERIAL PRIMARY KEY,
    id_workshop INT NOT NULL REFERENCES workshops(id_workshop) ON DELETE CASCADE,
    icon_type VARCHAR(50) NOT NULL,
    pos_x NUMERIC(18,2) NOT NULL,
    pos_y NUMERIC(18,2) NOT NULL
);

CREATE TABLE IF NOT EXISTS equipment_types (
    id_equipment_type SERIAL PRIMARY KEY,
    type_name VARCHAR(100) NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS equipment (
    id_equipment SERIAL PRIMARY KEY,
    inventory_number VARCHAR(100) NOT NULL UNIQUE,
    id_equipment_type INT NOT NULL REFERENCES equipment_types(id_equipment_type),
    equipment_name VARCHAR(255) NOT NULL,
    id_workshop INT REFERENCES workshops(id_workshop) ON DELETE SET NULL
);

CREATE TABLE IF NOT EXISTS equipment_failures (
    id_equipment_failure SERIAL PRIMARY KEY,
    id_equipment INT NOT NULL REFERENCES equipment(id_equipment),
    failure_start TIMESTAMP NOT NULL,
    failure_end TIMESTAMP,
    failure_reason VARCHAR(255) NOT NULL,
    id_master_user INT NOT NULL REFERENCES users(id_user)
);

CREATE TABLE IF NOT EXISTS order_quality_checks (
    id_order_quality_check SERIAL PRIMARY KEY,
    id_order INT NOT NULL REFERENCES orders(id_order) ON DELETE CASCADE,
    parameter_name VARCHAR(255) NOT NULL,
    grade_sign VARCHAR(1) NOT NULL,
    comment_text TEXT,
    checked_at TIMESTAMP NOT NULL DEFAULT NOW(),
    id_master_user INT NOT NULL REFERENCES users(id_user)
);

-- ========== Спецификации (сессия 3) ==========
CREATE TABLE IF NOT EXISTS spec_materials (
    id_spec_material SERIAL PRIMARY KEY,
    id_product INT NOT NULL REFERENCES products(id_product) ON DELETE CASCADE,
    id_material INT NOT NULL REFERENCES materials(id_material),
    quantity_per_unit NUMERIC(18,3) NOT NULL
);

CREATE TABLE IF NOT EXISTS spec_components (
    id_spec_component SERIAL PRIMARY KEY,
    id_product INT NOT NULL REFERENCES products(id_product) ON DELETE CASCADE,
    id_component INT NOT NULL REFERENCES components(id_component),
    quantity_per_unit NUMERIC(18,3) NOT NULL
);

CREATE TABLE IF NOT EXISTS spec_operations (
    id_spec_operation SERIAL PRIMARY KEY,
    id_product INT NOT NULL REFERENCES products(id_product) ON DELETE CASCADE,
    operation_name VARCHAR(255) NOT NULL,
    operation_description TEXT,
    duration_hours NUMERIC(18,2) NOT NULL DEFAULT 1,
    sort_order INT NOT NULL DEFAULT 0
);

CREATE TABLE IF NOT EXISTS spec_assembly_units (
    id_spec_assembly_unit SERIAL PRIMARY KEY,
    id_product INT NOT NULL REFERENCES products(id_product) ON DELETE CASCADE,
    id_child_product INT NOT NULL REFERENCES products(id_product),
    quantity_per_unit NUMERIC(18,3) NOT NULL
);

CREATE TABLE IF NOT EXISTS product_drawings (
    id_product_drawing SERIAL PRIMARY KEY,
    id_product INT NOT NULL REFERENCES products(id_product) ON DELETE CASCADE,
    file_name VARCHAR(255) NOT NULL,
    file_data BYTEA NOT NULL
);

CREATE INDEX IF NOT EXISTS ix_orders_customer ON orders(id_customer_user);
CREATE INDEX IF NOT EXISTS ix_orders_status ON orders(status);
CREATE INDEX IF NOT EXISTS ix_order_status_history_order ON order_status_history(id_order);

COMMIT;

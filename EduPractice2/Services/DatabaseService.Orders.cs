using EduPractice2.Models;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace EduPractice2.Services;

public partial class DatabaseService
{
    public async Task<List<Product>> GetProductsAsync()
    {
        var list = new List<Product>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT id_product, product_name, dimensions_text FROM products ORDER BY product_name", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            list.Add(new Product { IdProduct = r.GetInt32(0), ProductName = r.GetString(1), DimensionsText = r.IsDBNull(2) ? "" : r.GetString(2) });
        return list;
    }

    public async Task<List<OrderItem>> GetOrdersAsync(string roleName, int userId, string filter)
    {
        var list = new List<OrderItem>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();

        var sql = @"
            SELECT o.id_order, o.order_number, o.order_date, o.order_name, o.id_product, p.product_name,
                   o.id_customer_user, cu.full_name, o.id_manager_user, mu.full_name,
                   o.order_cost, o.planned_finish_date, o.status, o.reject_reason, o.product_description, o.order_quantity
            FROM orders o
            JOIN products p ON o.id_product = p.id_product
            JOIN users cu ON o.id_customer_user = cu.id_user
            LEFT JOIN users mu ON o.id_manager_user = mu.id_user
            WHERE 1=1";

        if (roleName == "Заказчик") sql += " AND o.id_customer_user = @uid";
        else if (roleName == "Менеджер") sql += " AND (o.status = 'Новый' OR o.id_manager_user = @uid)";
        else if (roleName == "Конструктор") sql += " AND o.status = 'Составление спецификации'";
        else if (roleName == "Мастер") sql += " AND o.status IN ('Производство','Контроль')";

        if (filter == "Новые") sql += " AND o.status IN ('Новый','Составление спецификации','Подтверждение')";
        else if (filter == "Текущие") sql += " AND o.status IN ('Закупка','Производство','Контроль')";
        else if (filter == "Выполненные") sql += " AND o.status IN ('Готов','Закрыт')";
        else if (filter == "Отклоненные") sql += " AND o.status IN ('Отклонен','Отменен')";

        sql += " ORDER BY o.order_date DESC, o.id_order DESC";

        await using var cmd = new NpgsqlCommand(sql, conn);
        if (roleName is "Заказчик" or "Менеджер")
            cmd.Parameters.AddWithValue("uid", userId);

        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            list.Add(new OrderItem
            {
                IdOrder = r.GetInt32(0),
                OrderNumber = r.GetString(1),
                OrderDate = DateOnly.FromDateTime(r.GetDateTime(2)),
                OrderName = r.GetString(3),
                IdProduct = r.GetInt32(4),
                ProductName = r.GetString(5),
                IdCustomerUser = r.GetInt32(6),
                CustomerName = r.IsDBNull(7) ? "" : r.GetString(7),
                IdManagerUser = r.IsDBNull(8) ? null : r.GetInt32(8),
                ManagerName = r.IsDBNull(9) ? null : r.GetString(9),
                OrderCost = r.IsDBNull(10) ? null : r.GetDecimal(10),
                PlannedFinishDate = r.IsDBNull(11) ? null : DateOnly.FromDateTime(r.GetDateTime(11)),
                Status = r.GetString(12),
                RejectReason = r.IsDBNull(13) ? null : r.GetString(13),
                ProductDescription = r.IsDBNull(14) ? null : r.GetString(14),
                OrderQuantity = r.GetDecimal(15)
            });
        }
        return list;
    }

    public async Task<int> CountOrdersSameCustomerDayAsync(int customerUserId, DateOnly date)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT COUNT(*) FROM orders WHERE id_customer_user=@u AND order_date=@d", conn);
        cmd.Parameters.AddWithValue("u", customerUserId);
        cmd.Parameters.AddWithValue("d", date);
        return Convert.ToInt32(await cmd.ExecuteScalarAsync());
    }

    public async Task<int> CreateOrderAsync(int customerUserId, string orderName, int productId, decimal qty, string? description)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        var date = DateOnly.FromDateTime(DateTime.Today);
        var fullName = await GetUserFullNameAsync(conn, customerUserId);
        var cnt = await CountOrdersSameCustomerDayAsync(customerUserId, date);
        var number = OrderNumberBuilder.Build(fullName, date, cnt);

        await using var cmd = new NpgsqlCommand(@"
            INSERT INTO orders (order_number, order_date, order_name, id_product, id_customer_user, status, product_description, order_quantity)
            VALUES (@num, @dt, @name, @prod, @cust, 'Новый', @desc, @qty) RETURNING id_order", conn);
        cmd.Parameters.AddWithValue("num", number);
        cmd.Parameters.AddWithValue("dt", date);
        cmd.Parameters.AddWithValue("name", orderName);
        cmd.Parameters.AddWithValue("prod", productId);
        cmd.Parameters.AddWithValue("cust", customerUserId);
        cmd.Parameters.AddWithValue("desc", description ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("qty", qty);
        var id = Convert.ToInt32(await cmd.ExecuteScalarAsync());
        await AddStatusHistoryAsync(conn, id, null, "Новый", customerUserId);
        return id;
    }

    private static async Task<string?> GetUserFullNameAsync(NpgsqlConnection conn, int userId)
    {
        await using var cmd = new NpgsqlCommand("SELECT full_name FROM users WHERE id_user=@id", conn);
        cmd.Parameters.AddWithValue("id", userId);
        return (await cmd.ExecuteScalarAsync()) as string;
    }

    public async Task ChangeOrderStatusAsync(int orderId, string newStatus, int? changedByUserId, string? rejectReason = null, int? managerUserId = null)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await using var getCmd = new NpgsqlCommand("SELECT status FROM orders WHERE id_order=@id", conn, tx);
        getCmd.Parameters.AddWithValue("id", orderId);
        var oldStatus = (string?)await getCmd.ExecuteScalarAsync();

        var upd = "UPDATE orders SET status=@st";
        if (rejectReason != null) upd += ", reject_reason=@rr";
        if (managerUserId != null) upd += ", id_manager_user=@mgr";
        upd += " WHERE id_order=@id";

        await using var cmd = new NpgsqlCommand(upd, conn, tx);
        cmd.Parameters.AddWithValue("st", newStatus);
        cmd.Parameters.AddWithValue("id", orderId);
        if (rejectReason != null) cmd.Parameters.AddWithValue("rr", rejectReason);
        if (managerUserId != null) cmd.Parameters.AddWithValue("mgr", managerUserId.Value);
        await cmd.ExecuteNonQueryAsync();

        await AddStatusHistoryAsync(conn, orderId, oldStatus, newStatus, changedByUserId, tx);
        await tx.CommitAsync();
    }

    public async Task SetOrderCostAndDateAsync(int orderId, decimal cost, DateOnly plannedDate, int userId)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "UPDATE orders SET order_cost=@c, planned_finish_date=@d WHERE id_order=@id", conn);
        cmd.Parameters.AddWithValue("c", cost);
        cmd.Parameters.AddWithValue("d", plannedDate);
        cmd.Parameters.AddWithValue("id", orderId);
        await cmd.ExecuteNonQueryAsync();
        await ChangeOrderStatusAsync(orderId, "Подтверждение", userId);
    }

    public async Task DeleteOrderAsync(int orderId)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("DELETE FROM orders WHERE id_order=@id", conn);
        cmd.Parameters.AddWithValue("id", orderId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<bool> WriteOffMaterialsAsync(int orderId)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();

        await using var oCmd = new NpgsqlCommand("SELECT id_product, order_quantity FROM orders WHERE id_order=@id", conn, tx);
        oCmd.Parameters.AddWithValue("id", orderId);
        await using var or = await oCmd.ExecuteReaderAsync();
        if (!await or.ReadAsync()) { await tx.RollbackAsync(); return false; }
        var productId = or.GetInt32(0);
        var qty = or.GetDecimal(1);
        await or.CloseAsync();

        var needs = new List<(string type, int id, decimal need)>();
        await using (var mCmd = new NpgsqlCommand("SELECT id_material, quantity_per_unit FROM spec_materials WHERE id_product=@p", conn, tx))
        {
            mCmd.Parameters.AddWithValue("p", productId);
            await using var mr = await mCmd.ExecuteReaderAsync();
            while (await mr.ReadAsync()) needs.Add(("m", mr.GetInt32(0), mr.GetDecimal(1) * qty));
        }
        await using (var cCmd = new NpgsqlCommand("SELECT id_component, quantity_per_unit FROM spec_components WHERE id_product=@p", conn, tx))
        {
            cCmd.Parameters.AddWithValue("p", productId);
            await using var cr = await cCmd.ExecuteReaderAsync();
            while (await cr.ReadAsync()) needs.Add(("c", cr.GetInt32(0), cr.GetDecimal(1) * qty));
        }

        foreach (var (type, id, need) in needs)
        {
            var table = type == "m" ? "materials" : "components";
            var col = type == "m" ? "id_material" : "id_component";
            await using var chk = new NpgsqlCommand($"SELECT quantity_in_stock FROM {table} WHERE {col}=@id", conn, tx);
            chk.Parameters.AddWithValue("id", id);
            var stock = Convert.ToDecimal(await chk.ExecuteScalarAsync() ?? 0m);
            if (stock < need) { await tx.RollbackAsync(); return false; }
            await using var upd = new NpgsqlCommand($"UPDATE {table} SET quantity_in_stock = quantity_in_stock - @n WHERE {col}=@id", conn, tx);
            upd.Parameters.AddWithValue("n", need);
            upd.Parameters.AddWithValue("id", id);
            await upd.ExecuteNonQueryAsync();
        }

        await tx.CommitAsync();
        return true;
    }

    public async Task<List<string>> GetOrderHistoryAsync(int orderId)
    {
        var list = new List<string>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT changed_at, COALESCE(old_status,'-'), new_status FROM order_status_history WHERE id_order=@id ORDER BY changed_at DESC", conn);
        cmd.Parameters.AddWithValue("id", orderId);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            list.Add($"{r.GetDateTime(0):dd.MM.yyyy HH:mm} | {r.GetString(1)} -> {r.GetString(2)}");
        return list;
    }

    private static async Task AddStatusHistoryAsync(NpgsqlConnection conn, int orderId, string? oldStatus, string newStatus, int? userId, NpgsqlTransaction? tx = null)
    {
        await using var cmd = new NpgsqlCommand(
            "INSERT INTO order_status_history (id_order, old_status, new_status, id_changed_by_user) VALUES (@o,@old,@new,@u)", conn, tx);
        cmd.Parameters.AddWithValue("o", orderId);
        cmd.Parameters.AddWithValue("old", oldStatus ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("new", newStatus);
        cmd.Parameters.AddWithValue("u", userId ?? (object)DBNull.Value);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<bool> HasPositiveQualityChecksAsync(int orderId)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cnt = new NpgsqlCommand("SELECT COUNT(*) FROM order_quality_checks WHERE id_order=@id", conn);
        cnt.Parameters.AddWithValue("id", orderId);
        var c = Convert.ToInt32(await cnt.ExecuteScalarAsync());
        if (c == 0) return false;
        await using var bad = new NpgsqlCommand("SELECT COUNT(*) FROM order_quality_checks WHERE id_order=@id AND grade_sign <> '+'", conn);
        bad.Parameters.AddWithValue("id", orderId);
        return Convert.ToInt32(await bad.ExecuteScalarAsync()) == 0;
    }

    public async Task AddQualityCheckAsync(int orderId, int masterUserId, string parameter, string grade, string? comment)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "INSERT INTO order_quality_checks (id_order, parameter_name, grade_sign, comment_text, id_master_user) VALUES (@o,@p,@g,@c,@m)", conn);
        cmd.Parameters.AddWithValue("o", orderId);
        cmd.Parameters.AddWithValue("p", parameter);
        cmd.Parameters.AddWithValue("g", grade);
        cmd.Parameters.AddWithValue("c", comment ?? (object)DBNull.Value);
        cmd.Parameters.AddWithValue("m", masterUserId);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<string> BuildStockReportAsync()
    {
        var lines = new List<string> { "ОТЧЁТ ПО СКЛАДУ", $"Дата: {DateTime.Now:dd.MM.yyyy HH:mm}", "" };
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using (var cmd = new NpgsqlCommand("SELECT article, material_name, quantity_in_stock, unit_name, purchase_price FROM materials ORDER BY article", conn))
        {
            await using var r = await cmd.ExecuteReaderAsync();
            lines.Add("--- Материалы ---");
            while (await r.ReadAsync())
                lines.Add($"{r.GetString(0)} | {r.GetString(1)} | {r.GetDecimal(2)} {r.GetString(3)} | цена {r.GetDecimal(4)}");
        }
        await using (var cmd = new NpgsqlCommand("SELECT article, component_name, quantity_in_stock, unit_name, purchase_price FROM components ORDER BY article", conn))
        {
            await using var r = await cmd.ExecuteReaderAsync();
            lines.Add("");
            lines.Add("--- Комплектующие ---");
            while (await r.ReadAsync())
                lines.Add($"{r.GetString(0)} | {r.GetString(1)} | {r.GetDecimal(2)} {r.GetString(3)} | цена {r.GetDecimal(4)}");
        }
        return string.Join(Environment.NewLine, lines);
    }
}

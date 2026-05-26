using EduPractice2.Models;
using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace EduPractice2.Services;

public partial class DatabaseService
{
    public async Task<List<MaterialItem>> GetMaterialsAsync()
    {
        var list = new List<MaterialItem>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT id_material, article, material_name, unit_name, quantity_in_stock, material_type, purchase_price FROM materials ORDER BY article", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            list.Add(new MaterialItem
            {
                IdMaterial = r.GetInt32(0), Article = r.GetString(1), MaterialName = r.GetString(2),
                UnitName = r.GetString(3), QuantityInStock = r.GetDecimal(4), MaterialType = r.GetString(5), PurchasePrice = r.GetDecimal(6)
            });
        return list;
    }

    public async Task SaveMaterialAsync(MaterialItem m)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        if (m.IdMaterial == 0)
        {
            await using var cmd = new NpgsqlCommand(@"
                INSERT INTO materials (article, material_name, unit_name, quantity_in_stock, material_type, purchase_price)
                VALUES (@a,@n,@u,@q,@t,@p)", conn);
            FillMaterialParams(cmd, m);
            await cmd.ExecuteNonQueryAsync();
        }
        else
        {
            await using var cmd = new NpgsqlCommand(@"
                UPDATE materials SET article=@a, material_name=@n, unit_name=@u, quantity_in_stock=@q, material_type=@t, purchase_price=@p
                WHERE id_material=@id", conn);
            FillMaterialParams(cmd, m);
            cmd.Parameters.AddWithValue("id", m.IdMaterial);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    private static void FillMaterialParams(NpgsqlCommand cmd, MaterialItem m)
    {
        cmd.Parameters.AddWithValue("a", m.Article);
        cmd.Parameters.AddWithValue("n", m.MaterialName);
        cmd.Parameters.AddWithValue("u", m.UnitName);
        cmd.Parameters.AddWithValue("q", m.QuantityInStock);
        cmd.Parameters.AddWithValue("t", m.MaterialType);
        cmd.Parameters.AddWithValue("p", m.PurchasePrice);
    }

    public async Task DeleteMaterialAsync(int id)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("DELETE FROM materials WHERE id_material=@id", conn);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<ComponentItem>> GetComponentsAsync()
    {
        var list = new List<ComponentItem>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT id_component, article, component_name, component_type, unit_name, quantity_in_stock, purchase_price FROM components ORDER BY article", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            list.Add(new ComponentItem
            {
                IdComponent = r.GetInt32(0), Article = r.GetString(1), ComponentName = r.GetString(2),
                ComponentType = r.GetString(3), UnitName = r.GetString(4), QuantityInStock = r.GetDecimal(5), PurchasePrice = r.GetDecimal(6)
            });
        return list;
    }

    public async Task SaveComponentAsync(ComponentItem c)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        if (c.IdComponent == 0)
        {
            await using var cmd = new NpgsqlCommand(@"
                INSERT INTO components (article, component_name, component_type, unit_name, quantity_in_stock, purchase_price)
                VALUES (@a,@n,@t,@u,@q,@p)", conn);
            FillComponentParams(cmd, c);
            await cmd.ExecuteNonQueryAsync();
        }
        else
        {
            await using var cmd = new NpgsqlCommand(@"
                UPDATE components SET article=@a, component_name=@n, component_type=@t, unit_name=@u, quantity_in_stock=@q, purchase_price=@p
                WHERE id_component=@id", conn);
            FillComponentParams(cmd, c);
            cmd.Parameters.AddWithValue("id", c.IdComponent);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    private static void FillComponentParams(NpgsqlCommand cmd, ComponentItem c)
    {
        cmd.Parameters.AddWithValue("a", c.Article);
        cmd.Parameters.AddWithValue("n", c.ComponentName);
        cmd.Parameters.AddWithValue("t", c.ComponentType);
        cmd.Parameters.AddWithValue("u", c.UnitName);
        cmd.Parameters.AddWithValue("q", c.QuantityInStock);
        cmd.Parameters.AddWithValue("p", c.PurchasePrice);
    }

    public async Task DeleteComponentAsync(int id)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("DELETE FROM components WHERE id_component=@id", conn);
        cmd.Parameters.AddWithValue("id", id);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<WorkshopItem>> GetWorkshopsAsync()
    {
        var list = new List<WorkshopItem>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT id_workshop, workshop_name FROM workshops ORDER BY workshop_name", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            list.Add(new WorkshopItem { IdWorkshop = r.GetInt32(0), WorkshopName = r.GetString(1) });
        return list;
    }

    public async Task<List<string>> GetSpecLinesAsync(int productId)
    {
        var lines = new List<string>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using (var cmd = new NpgsqlCommand(@"
            SELECT m.article, m.material_name, sm.quantity_per_unit, m.unit_name
            FROM spec_materials sm JOIN materials m ON sm.id_material = m.id_material WHERE sm.id_product=@p", conn))
        {
            cmd.Parameters.AddWithValue("p", productId);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) lines.Add($"Материал: {r.GetString(0)} {r.GetString(1)} — {r.GetDecimal(2)} {r.GetString(3)}");
        }
        await using (var cmd = new NpgsqlCommand(@"
            SELECT c.article, c.component_name, sc.quantity_per_unit, c.unit_name
            FROM spec_components sc JOIN components c ON sc.id_component = c.id_component WHERE sc.id_product=@p", conn))
        {
            cmd.Parameters.AddWithValue("p", productId);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) lines.Add($"Комплектующее: {r.GetString(0)} {r.GetString(1)} — {r.GetDecimal(2)} {r.GetString(3)}");
        }
        await using (var cmd = new NpgsqlCommand(
            "SELECT operation_name, duration_hours, operation_description FROM spec_operations WHERE id_product=@p ORDER BY sort_order", conn))
        {
            cmd.Parameters.AddWithValue("p", productId);
            await using var r = await cmd.ExecuteReaderAsync();
            while (await r.ReadAsync()) lines.Add($"Операция: {r.GetString(0)} ({r.GetDecimal(1)} ч.) — {r.GetString(2)}");
        }
        return lines;
    }
}

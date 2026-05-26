using Npgsql;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace EduPractice2.Services;

public partial class DatabaseService
{
    public record SpecMaterialRow(int IdMaterial, decimal QtyPerUnit);
    public record SpecComponentRow(int IdComponent, decimal QtyPerUnit);
    public record SpecAssemblyRow(int IdChildProduct, decimal QtyPerUnit);
    public record SpecOperationRow(string OperationName, decimal DurationHours, int SortOrder);
    public record MaterialRow(int Id, string Article, string Name, decimal Stock, decimal Price, string? SupplierName);
    public record ComponentRow(int Id, string Article, string Name, decimal Stock, decimal Price, string? SupplierName);
    public record EquipmentRow(int Id, int TypeId, string InventoryNumber, string Name);
    public record ProductRow(int Id, string Name);

    public async Task<ProductRow?> GetProductAsync(int productId)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT id_product, product_name FROM products WHERE id_product=@id", conn);
        cmd.Parameters.AddWithValue("id", productId);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;
        return new ProductRow(r.GetInt32(0), r.GetString(1));
    }

    public async Task<List<SpecMaterialRow>> GetSpecMaterialsAsync(int productId)
    {
        var list = new List<SpecMaterialRow>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT id_material, quantity_per_unit FROM spec_materials WHERE id_product=@p", conn);
        cmd.Parameters.AddWithValue("p", productId);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) list.Add(new SpecMaterialRow(r.GetInt32(0), r.GetDecimal(1)));
        return list;
    }

    public async Task<List<SpecComponentRow>> GetSpecComponentsAsync(int productId)
    {
        var list = new List<SpecComponentRow>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT id_component, quantity_per_unit FROM spec_components WHERE id_product=@p", conn);
        cmd.Parameters.AddWithValue("p", productId);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) list.Add(new SpecComponentRow(r.GetInt32(0), r.GetDecimal(1)));
        return list;
    }

    public async Task<List<SpecAssemblyRow>> GetSpecAssembliesAsync(int productId)
    {
        var list = new List<SpecAssemblyRow>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT id_child_product, quantity_per_unit FROM spec_assembly_units WHERE id_product=@p", conn);
        cmd.Parameters.AddWithValue("p", productId);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) list.Add(new SpecAssemblyRow(r.GetInt32(0), r.GetDecimal(1)));
        return list;
    }

    public async Task<List<SpecOperationRow>> GetSpecOperationsAsync(int productId)
    {
        var list = new List<SpecOperationRow>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT operation_name, duration_hours, sort_order FROM spec_operations WHERE id_product=@p ORDER BY sort_order", conn);
        cmd.Parameters.AddWithValue("p", productId);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync()) list.Add(new SpecOperationRow(r.GetString(0), r.GetDecimal(1), r.GetInt32(2)));
        return list;
    }

    public async Task<MaterialRow?> GetMaterialAsync(int id)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(@"
            SELECT m.id_material, m.article, m.material_name, m.quantity_in_stock, m.purchase_price, s.supplier_name
            FROM materials m LEFT JOIN suppliers s ON m.id_supplier = s.id_supplier WHERE m.id_material=@id", conn);
        cmd.Parameters.AddWithValue("id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;
        return new MaterialRow(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetDecimal(3), r.GetDecimal(4), r.IsDBNull(5) ? null : r.GetString(5));
    }

    public async Task<ComponentRow?> GetComponentAsync(int id)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(@"
            SELECT c.id_component, c.article, c.component_name, c.quantity_in_stock, c.purchase_price, s.supplier_name
            FROM components c LEFT JOIN suppliers s ON c.id_supplier = s.id_supplier WHERE c.id_component=@id", conn);
        cmd.Parameters.AddWithValue("id", id);
        await using var r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync()) return null;
        return new ComponentRow(r.GetInt32(0), r.GetString(1), r.GetString(2), r.GetDecimal(3), r.GetDecimal(4), r.IsDBNull(5) ? null : r.GetString(5));
    }

    public async Task<List<EquipmentRow>> GetEquipmentAsync()
    {
        var list = new List<EquipmentRow>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT id_equipment, id_equipment_type, inventory_number, equipment_name FROM equipment", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            list.Add(new EquipmentRow(r.GetInt32(0), r.GetInt32(1), r.GetString(2), r.GetString(3)));
        return list;
    }
}

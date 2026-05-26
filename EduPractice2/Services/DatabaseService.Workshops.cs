using EduPractice2.Models;
using Npgsql;
using NpgsqlTypes;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace EduPractice2.Services;

public partial class DatabaseService
{
    public record WorkshopPlanDto(int IdWorkshop, string WorkshopName, byte[]? PlanImage);
    public record PlanItemDto(int? Id, string IconType, decimal PosX, decimal PosY);
    public record OrderDrawingDto(int Id, string FileName);

    public async Task<List<WorkshopPlanDto>> GetWorkshopsForPlanningAsync()
    {
        var list = new List<WorkshopPlanDto>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand("SELECT id_workshop, workshop_name, plan_image FROM workshops ORDER BY workshop_name", conn);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
        {
            byte[]? img = r.IsDBNull(2) ? null : (byte[])r.GetValue(2);
            list.Add(new WorkshopPlanDto(r.GetInt32(0), r.GetString(1), img));
        }
        return list;
    }

    public async Task<List<PlanItemDto>> GetWorkshopPlanItemsAsync(int workshopId)
    {
        var list = new List<PlanItemDto>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT id_workshop_plan_item, icon_type, pos_x, pos_y FROM workshop_plan_items WHERE id_workshop=@id", conn);
        cmd.Parameters.AddWithValue("id", workshopId);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            list.Add(new PlanItemDto(r.GetInt32(0), r.GetString(1), r.GetDecimal(2), r.GetDecimal(3)));
        return list;
    }

    public async Task SaveWorkshopPlanItemsAsync(int workshopId, IEnumerable<PlanItemDto> items)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var tx = await conn.BeginTransactionAsync();
        await using (var del = new NpgsqlCommand("DELETE FROM workshop_plan_items WHERE id_workshop=@id", conn, tx))
        {
            del.Parameters.AddWithValue("id", workshopId);
            await del.ExecuteNonQueryAsync();
        }
        foreach (var item in items)
        {
            await using var ins = new NpgsqlCommand(
                "INSERT INTO workshop_plan_items (id_workshop, icon_type, pos_x, pos_y) VALUES (@w,@t,@x,@y)", conn, tx);
            ins.Parameters.AddWithValue("w", workshopId);
            ins.Parameters.AddWithValue("t", item.IconType);
            ins.Parameters.AddWithValue("x", item.PosX);
            ins.Parameters.AddWithValue("y", item.PosY);
            await ins.ExecuteNonQueryAsync();
        }
        await tx.CommitAsync();
    }

    public async Task AddOrderDrawingsAsync(int orderId, IEnumerable<(string FileName, byte[] FileData)> files)
    {
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        foreach (var (name, data) in files)
        {
            await using var cmd = new NpgsqlCommand(
                "INSERT INTO order_drawings (id_order, file_name, file_data) VALUES (@o,@n,@d)", conn);
            cmd.Parameters.AddWithValue("o", orderId);
            cmd.Parameters.AddWithValue("n", name);
            cmd.Parameters.AddWithValue("d", NpgsqlDbType.Bytea, data);
            await cmd.ExecuteNonQueryAsync();
        }
    }

    public async Task<List<OrderDrawingDto>> GetOrderDrawingsAsync(int orderId)
    {
        var list = new List<OrderDrawingDto>();
        await using var conn = new NpgsqlConnection(_connectionString);
        await conn.OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT id_order_drawing, file_name FROM order_drawings WHERE id_order=@id ORDER BY id_order_drawing", conn);
        cmd.Parameters.AddWithValue("id", orderId);
        await using var r = await cmd.ExecuteReaderAsync();
        while (await r.ReadAsync())
            list.Add(new OrderDrawingDto(r.GetInt32(0), r.GetString(1)));
        return list;
    }

    public async Task<int> CreateOrderWithDrawingsAsync(int customerUserId, string orderName, int productId, decimal qty, string? description,
        IEnumerable<(string FileName, byte[] FileData)>? drawings)
    {
        var id = await CreateOrderAsync(customerUserId, orderName, productId, qty, description);
        if (drawings != null)
            await AddOrderDrawingsAsync(id, drawings);
        return id;
    }
}

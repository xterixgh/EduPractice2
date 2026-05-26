using System;
using System.Collections.Generic;
using System.Linq;

namespace EduPractice2.Services;

public static class ProductionScheduler
{
    public class ScheduleItem
    {
        public string ProductName = "";
        public string OperationName = "";
        public string EquipmentMarking = "";
        public int StartMin;
        public int DurationMin;
        public int EndMin;
    }

    private class ProductNode
    {
        public int IdProduct;
        public string ProductName = "";
        public decimal Quantity;
        public List<int> ChildIds = new();
    }

    public static async System.Threading.Tasks.Task<List<ScheduleItem>> BuildAsync(DatabaseService db, int rootProductId, decimal rootQty)
    {
        var nodes = new Dictionary<int, ProductNode>();
        await BuildNodesAsync(db, rootProductId, rootQty, nodes);

        var completionTime = new Dictionary<int, int>();
        foreach (var node in nodes.Values.Where(n => n.ChildIds.Count == 0))
            completionTime[node.IdProduct] = 0;

        var equipment = await db.GetEquipmentAsync();
        var equipmentFree = equipment.ToDictionary(e => e.Id, _ => 0);
        var schedule = new List<ScheduleItem>();

        foreach (var node in nodes.Values.OrderByDescending(n => GetTotalMinutes(db, n.IdProduct) * (int)n.Quantity))
        {
            var readyTime = node.ChildIds.Select(cid => completionTime.GetValueOrDefault(cid)).DefaultIfEmpty(0).Max();
            var productEnd = ScheduleProduct(db, node, readyTime, equipment, equipmentFree, schedule);
            completionTime[node.IdProduct] = productEnd;
        }

        return schedule.OrderBy(s => s.StartMin).ToList();
    }

    private static async System.Threading.Tasks.Task BuildNodesAsync(DatabaseService db, int productId, decimal qty, Dictionary<int, ProductNode> nodes)
    {
        if (!nodes.ContainsKey(productId))
        {
            var p = await db.GetProductAsync(productId);
            nodes[productId] = new ProductNode { IdProduct = productId, ProductName = p?.Name ?? "?", Quantity = qty };
        }
        else
        {
            nodes[productId].Quantity += qty;
            return;
        }

        foreach (var child in await db.GetSpecAssembliesAsync(productId))
        {
            nodes[productId].ChildIds.Add(child.IdChildProduct);
            await BuildNodesAsync(db, child.IdChildProduct, qty * child.QtyPerUnit, nodes);
        }
    }

    private static int GetTotalMinutes(DatabaseService db, int productId)
    {
        var ops = db.GetSpecOperationsAsync(productId).GetAwaiter().GetResult();
        return ops.Sum(o => (int)(o.DurationHours * 60));
    }

    private static int ScheduleProduct(DatabaseService db, ProductNode node, int readyTime,
        List<DatabaseService.EquipmentRow> equipment, Dictionary<int, int> equipmentFree, List<ScheduleItem> schedule)
    {
        var ops = db.GetSpecOperationsAsync(node.IdProduct).GetAwaiter().GetResult();
        var currentStart = readyTime;
        foreach (var op in ops)
        {
            var duration = (int)(op.DurationHours * 60 * node.Quantity);
            if (duration <= 0) duration = 1;

            var selected = equipment.OrderBy(e => equipmentFree[e.Id]).FirstOrDefault();
            if (selected == null) continue;

            var start = Math.Max(readyTime, equipmentFree[selected.Id]);
            var item = new ScheduleItem
            {
                ProductName = node.ProductName,
                OperationName = op.OperationName,
                EquipmentMarking = selected.InventoryNumber,
                StartMin = start,
                DurationMin = duration,
                EndMin = start + duration
            };
            schedule.Add(item);
            equipmentFree[selected.Id] = item.EndMin;
            if (item.EndMin > currentStart) currentStart = item.EndMin;
        }
        return currentStart;
    }
}

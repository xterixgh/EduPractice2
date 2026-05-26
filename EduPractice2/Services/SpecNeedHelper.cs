using System;
using System.Collections.Generic;
using System.Linq;

namespace EduPractice2.Services;

public static class SpecNeedHelper
{
    public class NeedRow
    {
        public string ItemType = "";
        public string Article = "";
        public string Name = "";
        public decimal RequiredQty;
        public decimal StockQty;
        public decimal MissingQty;
        public decimal UnitPrice;
        public decimal TotalCost;
        public int DeliveryDays;
        public string WarehouseName = "";
    }

    public static List<NeedRow> BuildNeedRows(DatabaseService db, int productId, decimal quantity)
    {
        var materialNeed = new Dictionary<int, decimal>();
        var componentNeed = new Dictionary<int, decimal>();
        CollectNeeds(db, productId, quantity, materialNeed, componentNeed);

        var rows = new List<NeedRow>();
        foreach (var (id, need) in materialNeed)
        {
            var m = db.GetMaterialAsync(id).GetAwaiter().GetResult();
            if (m == null) continue;
            var missing = Math.Max(0, need - m.Stock);
            rows.Add(new NeedRow
            {
                ItemType = "Материал", Article = m.Article, Name = m.Name,
                RequiredQty = need, StockQty = m.Stock, MissingQty = missing,
                UnitPrice = m.Price, TotalCost = need * m.Price,
                DeliveryDays = missing > 0 ? 3 : 0,
                WarehouseName = m.SupplierName ?? "Склад"
            });
        }
        foreach (var (id, need) in componentNeed)
        {
            var c = db.GetComponentAsync(id).GetAwaiter().GetResult();
            if (c == null) continue;
            var missing = Math.Max(0, need - c.Stock);
            rows.Add(new NeedRow
            {
                ItemType = "Комплектующее", Article = c.Article, Name = c.Name,
                RequiredQty = need, StockQty = c.Stock, MissingQty = missing,
                UnitPrice = c.Price, TotalCost = need * c.Price,
                DeliveryDays = missing > 0 ? 5 : 0,
                WarehouseName = c.SupplierName ?? "Склад"
            });
        }
        return rows;
    }

    public static async System.Threading.Tasks.Task<List<NeedRow>> BuildNeedRowsAsync(DatabaseService db, int productId, decimal quantity)
    {
        var materialNeed = new Dictionary<int, decimal>();
        var componentNeed = new Dictionary<int, decimal>();
        await CollectNeedsAsync(db, productId, quantity, materialNeed, componentNeed);

        var rows = new List<NeedRow>();
        foreach (var (id, need) in materialNeed)
        {
            var m = await db.GetMaterialAsync(id);
            if (m == null) continue;
            var missing = Math.Max(0, need - m.Stock);
            rows.Add(new NeedRow
            {
                ItemType = "Материал", Article = m.Article, Name = m.Name,
                RequiredQty = need, StockQty = m.Stock, MissingQty = missing,
                UnitPrice = m.Price, TotalCost = need * m.Price,
                DeliveryDays = missing > 0 ? 3 : 0,
                WarehouseName = m.SupplierName ?? "Склад"
            });
        }
        foreach (var (id, need) in componentNeed)
        {
            var c = await db.GetComponentAsync(id);
            if (c == null) continue;
            var missing = Math.Max(0, need - c.Stock);
            rows.Add(new NeedRow
            {
                ItemType = "Комплектующее", Article = c.Article, Name = c.Name,
                RequiredQty = need, StockQty = c.Stock, MissingQty = missing,
                UnitPrice = c.Price, TotalCost = need * c.Price,
                DeliveryDays = missing > 0 ? 5 : 0,
                WarehouseName = c.SupplierName ?? "Склад"
            });
        }
        return rows;
    }

    private static async System.Threading.Tasks.Task CollectNeedsAsync(DatabaseService db, int productId, decimal quantity,
        Dictionary<int, decimal> materialNeed, Dictionary<int, decimal> componentNeed)
    {
        foreach (var sm in await db.GetSpecMaterialsAsync(productId))
            materialNeed[sm.IdMaterial] = materialNeed.GetValueOrDefault(sm.IdMaterial) + quantity * sm.QtyPerUnit;
        foreach (var sc in await db.GetSpecComponentsAsync(productId))
            componentNeed[sc.IdComponent] = componentNeed.GetValueOrDefault(sc.IdComponent) + quantity * sc.QtyPerUnit;
        foreach (var sa in await db.GetSpecAssembliesAsync(productId))
            await CollectNeedsAsync(db, sa.IdChildProduct, quantity * sa.QtyPerUnit, materialNeed, componentNeed);
    }

    private static void CollectNeeds(DatabaseService db, int productId, decimal quantity,
        Dictionary<int, decimal> materialNeed, Dictionary<int, decimal> componentNeed)
    {
        foreach (var sm in db.GetSpecMaterialsAsync(productId).GetAwaiter().GetResult())
            materialNeed[sm.IdMaterial] = materialNeed.GetValueOrDefault(sm.IdMaterial) + quantity * sm.QtyPerUnit;
        foreach (var sc in db.GetSpecComponentsAsync(productId).GetAwaiter().GetResult())
            componentNeed[sc.IdComponent] = componentNeed.GetValueOrDefault(sc.IdComponent) + quantity * sc.QtyPerUnit;
        foreach (var sa in db.GetSpecAssembliesAsync(productId).GetAwaiter().GetResult())
            CollectNeeds(db, sa.IdChildProduct, quantity * sa.QtyPerUnit, materialNeed, componentNeed);
    }
}

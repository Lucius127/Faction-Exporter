using System.Collections.Generic;
using System.Linq;
using RimWorld;
using Verse;

namespace FactionExporterTool;

public enum TraderStockSlot
{
    SettlementStock,
    Caravans,
    Visitors,
    Orbital
}

public sealed class TraderStockItemDraft
{
    public string thingDefName;
    public int minCount = 1;
    public int maxCount = 1;
}

public sealed class CustomTraderStockDraft
{
    public TraderStockSlot slot;
    public readonly List<TraderStockItemDraft> items = new List<TraderStockItemDraft>();

    internal string GeneratedDefName(string factionDefName) => factionDefName + "_CustomStock_" + slot;

    internal static bool CanSelect(ThingDef def) => def != null
        && def.category == ThingCategory.Item && def.tradeability.TraderCanSell();
}

public sealed partial class FactionExportDraft
{
    public readonly List<CustomTraderStockDraft> customTraderStocks = new List<CustomTraderStockDraft>();

    internal bool HasCaravanStock => caravanTraderKindDefNames.Any(value => !string.IsNullOrWhiteSpace(value))
        || customTraderStocks.Any(stock => stock.slot == TraderStockSlot.Caravans);
}

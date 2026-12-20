using System;
using System.Collections.Generic;
using RimWorld;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateCustomStocks(List<FactionValidationIssue> issues, FactionExportDraft draft)
    {
        HashSet<TraderStockSlot> slots = new HashSet<TraderStockSlot>();
        foreach (CustomTraderStockDraft stock in draft.customTraderStocks)
        {
            if (!Enum.IsDefined(typeof(TraderStockSlot), stock.slot) || !slots.Add(stock.slot))
                AddError(issues, "trade.custom.slot", FactionValidationArea.Trade, "Custom stock has an invalid or repeated slot.");
            if (stock.items.Count == 0)
                AddError(issues, "trade.custom.empty", FactionValidationArea.Trade, stock.slot + ": select at least one custom stock item or remove Custom.");
            string generatedName = stock.GeneratedDefName(draft.outputDefName);
            TraderKindDef loaded = DefDatabase<TraderKindDef>.GetNamedSilentFail(generatedName);
            if (loaded != null && !FactionExportXmlWriter.IsGeneratedExportDef(loaded))
                AddError(issues, "trade.custom.collision", FactionValidationArea.Trade, "Trader ID is already in use: " + generatedName + ".");
            HashSet<string> names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (TraderStockItemDraft item in stock.items)
            {
                ThingDef def = string.IsNullOrWhiteSpace(item.thingDefName) ? null : DefDatabase<ThingDef>.GetNamedSilentFail(item.thingDefName);
                if (!CustomTraderStockDraft.CanSelect(def))
                    AddError(issues, "trade.custom.item", FactionValidationArea.Trade, "Custom stock item is missing or cannot be sold: " + item.thingDefName + ".");
                if (!names.Add(item.thingDefName ?? string.Empty))
                    AddError(issues, "trade.custom.duplicate", FactionValidationArea.Trade, "Custom stock repeats item: " + item.thingDefName + ".");
                if (item.minCount < 0 || item.maxCount < 1 || item.minCount > item.maxCount)
                    AddError(issues, "trade.custom.count", FactionValidationArea.Trade, "Custom stock quantities need 0 <= minimum <= maximum and a maximum of at least 1.");
            }
        }
    }
}

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RimWorld;
using UnityEngine;
using Verse;

#pragma warning disable 0618

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow : Window
{
    private static IEnumerable<MemeDef> SelectableMemes(MemeCategory category)
    {
        return DefDatabase<MemeDef>.AllDefsListForReading
            .Where(def => def != null && def.category == category && !def.hiddenInChooseMemes)
            .OrderBy(PlayerFacingDefLabel);
    }

    private static bool MemeMatchesCategory(string defName, MemeCategory category)
    {
        MemeDef def = DefDatabase<MemeDef>.GetNamedSilentFail(defName);
        if (def == null)
        {
            return category == MemeCategory.Normal;
        }

        return def.category == category;
    }

    private static IEnumerable<TraderKindDef> SelectableTraderKinds(TraderStockSlot slot)
    {
        HashSet<string> referenced = ReferencedTraderKindDefNames(slot);
        foreach (TraderKindDef def in DefDatabase<TraderKindDef>.AllDefsListForReading)
        {
            if (def == null)
            {
                continue;
            }

            if (referenced.Contains(def.defName) || TraderKindLooksLikeSlot(def, slot))
            {
                yield return def;
            }
        }
    }

    private static HashSet<string> ReferencedTraderKindDefNames(TraderStockSlot slot)
    {
        HashSet<string> result = new HashSet<string>();
        foreach (FactionDef faction in DefDatabase<FactionDef>.AllDefsListForReading)
        {
            IEnumerable<TraderKindDef> defs = slot switch
            {
                TraderStockSlot.SettlementStock => faction.baseTraderKinds,
                TraderStockSlot.Caravans => faction.caravanTraderKinds,
                TraderStockSlot.Visitors => faction.visitorTraderKinds,
                TraderStockSlot.Orbital => faction.orbitalTraderKinds,
                _ => null
            };

            if (defs == null)
            {
                continue;
            }

            foreach (TraderKindDef def in defs.Where(def => def != null))
            {
                result.Add(def.defName);
            }
        }

        return result;
    }

    private static bool TraderKindLooksLikeSlot(TraderKindDef def, TraderStockSlot slot)
    {
        string name = def.defName ?? string.Empty;
        return slot switch
        {
            TraderStockSlot.SettlementStock => name.StartsWith("Base_", StringComparison.OrdinalIgnoreCase) || name.IndexOf("_Base_", StringComparison.OrdinalIgnoreCase) >= 0,
            TraderStockSlot.Caravans => name.StartsWith("Caravan_", StringComparison.OrdinalIgnoreCase) || name.IndexOf("_Caravan_", StringComparison.OrdinalIgnoreCase) >= 0,
            TraderStockSlot.Visitors => name.StartsWith("Visitor_", StringComparison.OrdinalIgnoreCase) || name.IndexOf("_Visitor_", StringComparison.OrdinalIgnoreCase) >= 0,
            TraderStockSlot.Orbital => name.StartsWith("Orbital_", StringComparison.OrdinalIgnoreCase) || name.IndexOf("_Orbital_", StringComparison.OrdinalIgnoreCase) >= 0,
            _ => false
        };
    }

    private static string TraderStockSlotLabel(TraderStockSlot slot)
    {
        return slot switch
        {
            TraderStockSlot.SettlementStock => "settlement stock",
            TraderStockSlot.Caravans => "caravan stock",
            TraderStockSlot.Visitors => "visitor stock",
            TraderStockSlot.Orbital => "orbital stock",
            _ => "trader kind"
        };
    }

}

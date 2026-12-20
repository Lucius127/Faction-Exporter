using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExportDraft
{
    public void RemoveLoadout(PawnLoadoutDraft loadout)
    {
        if (loadout == null || loadouts.Count <= 1)
        {
            return;
        }

        string removedId = loadout.id;
        loadouts.Remove(loadout);
        PawnLoadoutDraft fallback = FindOrCreateDefaultLoadout();
        foreach (FactionPawnRoleDraft role in roles.Where(role => role.loadoutId == removedId))
        {
            role.loadoutId = fallback.id;
        }
    }

    private string UniqueRoleId(string seed)
    {
        string cleaned = new string((seed ?? "Role")
            .Select(c => char.IsLetterOrDigit(c) ? c : '_')
            .ToArray());
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            cleaned = "Role";
        }

        string candidate = cleaned;
        int index = 2;
        while (roles.Any(role => role.id == candidate))
        {
            candidate = cleaned + index;
            index++;
        }
        return candidate;
    }

    private static string RoleLabelFromPawnKind(string defName)
    {
        PawnKindDef def = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
        string label = def?.label;
        if (!string.IsNullOrWhiteSpace(label))
        {
            return label.CapitalizeFirst();
        }
        return string.IsNullOrWhiteSpace(defName) ? "New role" : defName;
    }

    public static string PawnTypeFromPawnKind(string defName)
    {
        PawnKindDef def = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
        if (def?.factionLeader == true)
        {
            return "Leader";
        }
        return PawnTypeFromPawnKind(defName, def?.label);
    }

    private static string PawnTypeFromPawnKind(string defName, string label)
    {
        string haystack = ((defName ?? string.Empty) + " " + (label ?? string.Empty)).ToLowerInvariant();
        if (ContainsAny(haystack, "boss", "chief", "council", "praetor", "leader", "noble"))
        {
            return "Leader";
        }
        if (ContainsAny(haystack, "sniper"))
        {
            return "Sniper";
        }
        if (ContainsAny(haystack, "grenadier", "bomber", "breacher", "explosive"))
        {
            return "Explosive";
        }
        if (ContainsAny(haystack, "heavy", "elite"))
        {
            return "Heavy";
        }
        if (ContainsAny(haystack, "gunner", "shooter", "rifle", "mercenary"))
        {
            return "Gunner";
        }
        if (ContainsAny(haystack, "archer", "bow", "hunter"))
        {
            return "Archer";
        }
        if (ContainsAny(haystack, "melee", "warrior", "slasher", "berserker"))
        {
            return "Melee";
        }
        if (ContainsAny(haystack, "villager", "farmer", "miner", "logger", "citizen", "civilian"))
        {
            return "Civilian";
        }
        return "Guard";
    }

    private static bool ContainsAny(string value, params string[] needles)
    {
        return needles.Any(value.Contains);
    }

    private sealed class PawnRoleSeed
    {
        public PawnRoleSeed(string defName, string pawnType, float weight)
        {
            DefName = defName;
            PawnType = pawnType;
            Weight = weight;
        }

        public string DefName { get; }
        public string PawnType { get; }
        public float Weight { get; }
    }
}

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
    private void ShowAddXenotypeMenu()
    {
        ShowSimpleDefMenu(
            "Choose xenotype",
            SelectableXenotypes().Where(def => draft.xenotypeChances.All(entry => entry.xenotypeDefName != def.defName)),
            def => draft.xenotypeChances.Add(new XenotypeChanceDraft(def.defName, 0.01f)),
            "No more xenotypes available");
    }

    private void ShowXenotypeMenu(XenotypeChanceDraft entry)
    {
        ShowSimpleDefMenu(
            "Choose xenotype",
            SelectableXenotypes(),
            def => entry.xenotypeDefName = def.defName,
            "No xenotypes available");
    }

    private static IEnumerable<XenotypeDef> SelectableXenotypes()
    {
        return DefDatabase<XenotypeDef>.AllDefsListForReading
            .Where(def => def != null)
            .OrderBy(def => def.label ?? def.defName);
    }

    private IEnumerable<PawnKindDef> PrimaryPawnKinds(PawnKindPickerRole role)
    {
        List<string> defNames = new List<string>();
        FactionDef source = SourceFactionDefForDraft();
        AddPawnKindNamesFromFaction(source, role, defNames);
        AddPawnKindNamesFromDraft(role, defNames);

        if (role == PawnKindPickerRole.Basic && defNames.Count == 0)
        {
            AddPawnKindNamesFromFaction(source, PawnKindPickerRole.Options, defNames);
            AddPawnKindNamesFromDraft(PawnKindPickerRole.Options, defNames);
        }

        HashSet<string> seen = new HashSet<string>();
        foreach (string defName in defNames)
        {
            if (string.IsNullOrWhiteSpace(defName) || !seen.Add(defName))
            {
                continue;
            }

            PawnKindDef def = DefDatabase<PawnKindDef>.GetNamedSilentFail(defName);
            if (def != null)
            {
                yield return def;
            }
        }
    }

    private static IReadOnlyList<PawnKindDef> AllPawnKindsForRole(PawnKindPickerRole role)
    {
        int defCount = DefDatabase<PawnKindDef>.DefCount;
        if (cachedPawnKindCatalogDefCount != defCount)
        {
            CachedPawnKindsByRole.Clear();
            cachedPawnKindCatalogDefCount = defCount;
        }
        if (CachedPawnKindsByRole.TryGetValue(role, out List<PawnKindDef> cached))
        {
            return cached;
        }

        List<PawnKindDef> result = DefDatabase<PawnKindDef>.AllDefsListForReading
            .Where(def => PawnKindMatchesRole(def, role))
            .OrderBy(def => def.label ?? def.defName)
            .ToList();
        CachedPawnKindsByRole.Add(role, result);
        return result;
    }

    private static bool PawnKindMatchesRole(PawnKindDef def, PawnKindPickerRole role)
    {
        if (def == null)
        {
            return false;
        }

        return role switch
        {
            PawnKindPickerRole.Basic => IsHumanlikePawnKind(def) && !IsPlayerPawnKind(def),
            PawnKindPickerRole.Options => IsHumanlikePawnKind(def) && !def.trader && !IsPlayerPawnKind(def),
            PawnKindPickerRole.Guards => IsHumanlikePawnKind(def) && !def.trader && !IsPlayerPawnKind(def),
            PawnKindPickerRole.Traders => IsHumanlikePawnKind(def) && def.trader,
            PawnKindPickerRole.Carriers => IsPackAnimalPawnKind(def),
            PawnKindPickerRole.AnimalGuards => IsAnimalGuardPawnKind(def),
            _ => false,
        };
    }

    private static bool IsHumanlikePawnKind(PawnKindDef def)
    {
        return def?.race?.race?.Humanlike == true;
    }

    private static bool IsPlayerPawnKind(PawnKindDef def)
    {
        return def?.defaultFactionDef != null && def.defaultFactionDef.isPlayer;
    }

    private static string PawnKindRoleLabel(PawnKindPickerRole role)
    {
        return role switch
        {
            PawnKindPickerRole.Traders => "trader templates",
            PawnKindPickerRole.Carriers => "pack animals",
            PawnKindPickerRole.AnimalGuards => "animal guards",
            PawnKindPickerRole.Basic => "member templates",
            _ => "pawn type templates",
        };
    }

    private static string PawnKindMenuLabel(PawnKindPickerRole role, PawnKindDef def)
    {
        if (def == null)
        {
            return "none";
        }

        if (role == PawnKindPickerRole.Carriers || role == PawnKindPickerRole.AnimalGuards)
        {
            return PawnKindShortLabel(def.defName);
        }

        return PawnKindLabel(def.defName);
    }

    private void AddPawnKindNamesFromDraft(PawnKindPickerRole role, List<string> defNames)
    {
        if (draft == null)
        {
            return;
        }

        if (role == PawnKindPickerRole.Basic)
        {
            AddDefName(defNames, draft.basicMemberKindDefName);
            return;
        }

        foreach (PawnGroupMakerDraft group in draft.pawnGroups)
        {
            AddPawnKindNamesFromGroup(group, role, defNames);
        }
    }

    private static void AddPawnKindNamesFromFaction(FactionDef factionDef, PawnKindPickerRole role, List<string> defNames)
    {
        if (factionDef == null)
        {
            return;
        }

        if (role == PawnKindPickerRole.Basic)
        {
            AddDefName(defNames, factionDef.basicMemberKind?.defName);
            return;
        }

        if (factionDef.pawnGroupMakers == null)
        {
            return;
        }

        foreach (PawnGroupMaker group in factionDef.pawnGroupMakers)
        {
            AddPawnKindNamesFromGroup(group, role, defNames);
        }
    }

    private static void AddPawnKindNamesFromGroup(PawnGroupMakerDraft group, PawnKindPickerRole role, List<string> defNames)
    {
        if (group == null)
        {
            return;
        }

        switch (role)
        {
            case PawnKindPickerRole.Options:
                AddWeightedDefNames(defNames, group.options);
                break;
            case PawnKindPickerRole.Traders:
                AddWeightedDefNames(defNames, group.traders);
                break;
            case PawnKindPickerRole.Carriers:
                AddWeightedDefNames(defNames, group.carriers);
                break;
            case PawnKindPickerRole.Guards:
                AddWeightedDefNames(defNames, group.guards);
                break;
        }
    }

    private static void AddPawnKindNamesFromGroup(PawnGroupMaker group, PawnKindPickerRole role, List<string> defNames)
    {
        if (group == null)
        {
            return;
        }

        switch (role)
        {
            case PawnKindPickerRole.Options:
                AddPawnGenOptionDefNames(defNames, group.options);
                break;
            case PawnKindPickerRole.Traders:
                AddPawnGenOptionDefNames(defNames, group.traders);
                break;
            case PawnKindPickerRole.Carriers:
                AddPawnGenOptionDefNames(defNames, group.carriers);
                break;
            case PawnKindPickerRole.Guards:
                AddPawnGenOptionDefNames(defNames, group.guards);
                break;
        }
    }

    private static void AddWeightedDefNames(List<string> defNames, IEnumerable<WeightedDefDraft> values)
    {
        if (values == null)
        {
            return;
        }

        foreach (WeightedDefDraft value in values)
        {
            AddDefName(defNames, value.defName);
        }
    }

    private static void AddPawnGenOptionDefNames(List<string> defNames, IEnumerable<PawnGenOption> values)
    {
        if (values == null)
        {
            return;
        }

        foreach (PawnGenOption value in values)
        {
            AddDefName(defNames, value?.kind?.defName);
        }
    }

    private static void AddDefName(List<string> defNames, string defName)
    {
        if (!string.IsNullOrWhiteSpace(defName))
        {
            defNames.Add(defName);
        }
    }

}

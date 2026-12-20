using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public static partial class FactionExportXmlWriter
{
    private static void SetPawnKindXenotypeBehavior(XElement pawnKindDef, FactionExportDraft draft, PawnKindExportInfo pawnKind)
    {
        if (!ModsConfig.BiotechActive)
        {
            pawnKindDef.Elements("useFactionXenotypes").Remove();
            pawnKindDef.Elements("xenotypeSet").Remove();
            return;
        }
        PawnXenotypeRules rules = ResolvePawnXenotypeRules(draft, pawnKind.SourceDefName,
            pawnKind.OverrideXenotypes, pawnKind.AllowedXenotypes, IsCombatRolePawnKind(pawnKind), pawnKind.SourceElement);
        if (rules.PreserveTemplate)
        {
            return;
        }

        pawnKindDef.Elements("useFactionXenotypes").Remove();
        pawnKindDef.Elements("xenotypeSet").Remove();

        if (rules.UseFaction)
        {
            pawnKindDef.Add(new XElement("useFactionXenotypes", "true"));
            pawnKindDef.Add(new XElement("xenotypeSet", new XAttribute("Inherit", "False")));
            return;
        }

        List<XenotypeChanceDraft> chances = rules.Chances;

        pawnKindDef.Add(new XElement("useFactionXenotypes", "false"));
        if (chances.Count > 0)
        {
            pawnKindDef.Add(new XElement(
                "xenotypeSet",
                new XAttribute("Inherit", "False"),
                new XElement("xenotypeChances",
                    chances.Select(XenotypeChanceElement))));
        }
        else
        {
            pawnKindDef.Add(new XElement("xenotypeSet", new XAttribute("Inherit", "False")));
        }
    }

    private static List<XenotypeChanceDraft> NormalizedFactionXenotypeChances(FactionExportDraft draft)
    {
        List<XenotypeChanceDraft> raw = (draft?.xenotypeChances ?? Enumerable.Empty<XenotypeChanceDraft>())
            .Where(chance => !string.IsNullOrWhiteSpace(chance.xenotypeDefName) && chance.chance > 0f)
            .GroupBy(chance => chance.xenotypeDefName, StringComparer.OrdinalIgnoreCase)
            .Select(group => new XenotypeChanceDraft(group.Key, group.Sum(chance => Math.Max(0f, chance.chance))))
            .ToList();
        if (!raw.Any(chance => string.Equals(chance.xenotypeDefName, "Baseliner", StringComparison.OrdinalIgnoreCase)))
        {
            float nonBaselinerTotal = raw.Sum(chance => Math.Max(0f, chance.chance));
            float baselinerChance = Math.Max(0f, 1f - nonBaselinerTotal);
            if (baselinerChance > 0f)
            {
                raw.Add(new XenotypeChanceDraft("Baseliner", baselinerChance));
            }
        }

        return NormalizeXenotypeChances(raw);
    }

    private static List<XenotypeChanceDraft> NormalizedRoleXenotypeChances(FactionExportDraft draft, IReadOnlyList<string> allowedXenotypes)
    {
        List<XenotypeChanceDraft> raw = (allowedXenotypes ?? Array.Empty<string>())
            .Where(defName => !string.IsNullOrWhiteSpace(defName))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(defName => new XenotypeChanceDraft(defName, FactionXenotypeChance(draft, defName)))
            .Where(chance => chance.chance > 0f)
            .ToList();
        return NormalizeXenotypeChances(raw);
    }

    private static List<XenotypeChanceDraft> CombatCapableXenotypeChances(IEnumerable<XenotypeChanceDraft> chances)
    {
        List<XenotypeChanceDraft> result = (chances ?? Enumerable.Empty<XenotypeChanceDraft>())
            .Where(chance => IsCombatCapableXenotype(chance.xenotypeDefName))
            .Select(chance => new XenotypeChanceDraft(chance.xenotypeDefName, chance.chance))
            .ToList();
        if (result.Count == 0)
        {
            result.Add(new XenotypeChanceDraft("Baseliner", 1f));
        }

        return NormalizeXenotypeChances(result);
    }

    private static bool IsCombatCapableXenotype(string defName)
    {
        XenotypeDef def = DefDatabase<XenotypeDef>.GetNamedSilentFail(defName);
        return def == null || def.canGenerateAsCombatant;
    }

    private static List<XenotypeChanceDraft> NormalizeXenotypeChances(List<XenotypeChanceDraft> raw)
    {
        float total = raw.Sum(chance => chance.chance);
        if (total <= 0f)
        {
            return new List<XenotypeChanceDraft>();
        }

        foreach (XenotypeChanceDraft chance in raw)
        {
            chance.chance /= total;
        }
        return raw;
    }

    private static float FactionXenotypeChance(FactionExportDraft draft, string defName)
    {
        if (string.Equals(defName, "Baseliner", StringComparison.OrdinalIgnoreCase))
        {
            XenotypeChanceDraft explicitBaseliner = draft.xenotypeChances
                .FirstOrDefault(chance => string.Equals(chance.xenotypeDefName, "Baseliner", StringComparison.OrdinalIgnoreCase));
            if (explicitBaseliner != null)
            {
                return explicitBaseliner.chance;
            }

            float nonBaselinerTotal = draft.xenotypeChances
                .Where(chance => !string.Equals(chance.xenotypeDefName, "Baseliner", StringComparison.OrdinalIgnoreCase))
                .Sum(chance => Math.Max(0f, chance.chance));
            return Math.Max(0f, 1f - nonBaselinerTotal);
        }

        return draft.xenotypeChances
            .Where(chance => string.Equals(chance.xenotypeDefName, defName, StringComparison.OrdinalIgnoreCase))
            .Sum(chance => Math.Max(0f, chance.chance));
    }

}

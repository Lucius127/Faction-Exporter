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
    private static void AddPsycastOverrideIfNeeded(XElement pawnKindDef, FactionExportDraft draft, PawnKindExportInfo pawnKind)
    {
        if (pawnKind.PsycastProfile == PawnRolePsycastProfile.Template)
        {
            return;
        }

        pawnKindDef.Elements("abilities").Remove();
        pawnKindDef.Elements("titleRequired").Remove();
        pawnKindDef.Elements("minTitleRequired").Remove();
        pawnKindDef.Elements("titleSelectOne").Remove();
        pawnKindDef.Elements("royalTitleChance").Remove();

        if (pawnKind.PsycastProfile == PawnRolePsycastProfile.None)
        {
            return;
        }

        int psylinkLevel = PsycastLevel(pawnKind);
        if (psylinkLevel > 0)
        {
            AddRequiredTechHediffs(pawnKindDef, Enumerable.Repeat("PsychicAmplifier", Math.Min(6, psylinkLevel)));
        }

        List<string> abilities = pawnKind.PsycastAbilityDefNames.Count > 0
            ? pawnKind.PsycastAbilityDefNames
                .Where(defName => !string.IsNullOrWhiteSpace(defName))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
            : PsycastAbilityDefNamesForPaths(pawnKind.PsycastPathCategoryDefNames, psylinkLevel);
        if (abilities.Count > 0)
        {
            pawnKindDef.Add(new XElement("abilities",
                new XAttribute("Inherit", "False"),
                abilities.Select(PsycastAbilityReferenceElement)));
        }
    }

    private static bool TryAddPsycastRoyalTitle(XElement pawnKindDef, FactionExportDraft draft, PawnKindExportInfo pawnKind, int psylinkLevel)
    {
        if (pawnKind.PsycastTitleMode == PawnRolePsycastTitleMode.None)
        {
            return false;
        }

        FactionDef factionDef = RoyalTitleFactionDefForDraft(draft);
        if (factionDef?.HasRoyalTitles != true)
        {
            return false;
        }

        RoyalTitleDef title = null;
        if (pawnKind.PsycastTitleMode == PawnRolePsycastTitleMode.Required && !string.IsNullOrWhiteSpace(pawnKind.PsycastRoyalTitleDefName))
        {
            title = factionDef.RoyalTitlesAllInSeniorityOrderForReading
                .FirstOrDefault(candidate => string.Equals(candidate.defName, pawnKind.PsycastRoyalTitleDefName, StringComparison.OrdinalIgnoreCase));
            if (title != null)
            {
                pawnKindDef.Add(PsycastTitleElement("titleRequired", title.defName));
                return true;
            }
        }

        if (psylinkLevel <= 0)
        {
            return false;
        }

        title = factionDef.RoyalTitlesAllInSeniorityOrderForReading
            .Where(candidate => candidate.maxPsylinkLevel >= psylinkLevel)
            .OrderBy(candidate => candidate.seniority)
            .FirstOrDefault();
        if (title == null)
        {
            return false;
        }

        pawnKindDef.Add(PsycastTitleElement("minTitleRequired", title.defName));
        return true;
    }

    private static FactionDef RoyalTitleFactionDefForDraft(FactionExportDraft draft)
    {
        FactionDef output = string.IsNullOrWhiteSpace(draft?.outputDefName)
            ? null
            : DefDatabase<FactionDef>.GetNamedSilentFail(draft.outputDefName);
        if (output?.HasRoyalTitles == true)
        {
            return output;
        }

        FactionDef source = string.IsNullOrWhiteSpace(draft?.sourceDefName)
            ? null
            : DefDatabase<FactionDef>.GetNamedSilentFail(draft.sourceDefName);
        return source?.HasRoyalTitles == true ? source : null;
    }

    private static int PsycastLevel(PawnKindExportInfo pawnKind)
    {
        if (pawnKind.PsycastProfile == PawnRolePsycastProfile.Custom)
        {
            return Math.Max(0, Math.Min(6, pawnKind.PsycastPsylinkLevel));
        }

        return pawnKind.PsycastProfile switch
        {
            PawnRolePsycastProfile.Psylink1 => 1,
            PawnRolePsycastProfile.Psylink2 => 2,
            PawnRolePsycastProfile.Psylink3 => 3,
            PawnRolePsycastProfile.Psylink4 => 4,
            PawnRolePsycastProfile.Psylink5 => 5,
            PawnRolePsycastProfile.Psylink6 => 6,
            _ => 0
        };
    }

    private static List<string> PsycastAbilityDefNamesForPaths(IReadOnlyList<string> pathCategoryDefNames, int psylinkLevel)
    {
        if (psylinkLevel <= 0)
        {
            return new List<string>();
        }

        HashSet<string> selectedCategories = new HashSet<string>(
            pathCategoryDefNames ?? Array.Empty<string>(),
            StringComparer.OrdinalIgnoreCase);
        if (selectedCategories.Count == 0)
        {
            return new List<string>();
        }

        return DefDatabase<AbilityDef>.AllDefsListForReading
            .Where(def => def != null
                && def.IsPsycast
                && def.category != null
                && selectedCategories.Contains(def.category.defName)
                && def.level <= psylinkLevel)
            .OrderBy(def => def.category.displayOrder)
            .ThenBy(def => def.level)
            .ThenBy(def => def.defName)
            .Select(def => def.defName)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static void AddRequiredTechHediffs(XElement pawnKindDef, IEnumerable<string> defNames)
    {
        List<string> source = (defNames ?? Enumerable.Empty<string>())
            .Where(defName => !string.IsNullOrWhiteSpace(defName))
            .ToList();
        if (source.Count == 0)
        {
            return;
        }

        XElement required = pawnKindDef.Element("techHediffsRequired");
        if (required == null)
        {
            required = new XElement("techHediffsRequired");
            pawnKindDef.Add(required);
        }

        foreach (string defName in source)
        {
            required.Add(string.Equals(defName, "PsychicAmplifier", StringComparison.OrdinalIgnoreCase)
                ? PsylinkReferenceElement(defName)
                : new XElement("li", defName));
        }
    }

    private static XElement PsylinkReferenceElement(string defName)
    {
        return new XElement("li",
            new XAttribute("MayRequire", ModsConfig.RoyaltyActive ? "Ludeon.RimWorld.Royalty" : "Ludeon.RimWorld.Biotech"),
            defName);
    }

    private static XElement PsycastAbilityReferenceElement(string defName)
    {
        AbilityDef ability = DefDatabase<AbilityDef>.GetNamedSilentFail(defName);
        string packageId = ability?.modContentPack?.PackageId;
        return new XElement("li",
            new XAttribute("MayRequire", string.IsNullOrWhiteSpace(packageId) ? "Ludeon.RimWorld.Royalty" : packageId),
            defName);
    }

}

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
    private static string FactionNameMakerFor(FactionExportDraft draft)
    {
        FactionDef source = SourceFactionDefFor(draft);
        string sourceNameMaker = OfficialSourceFactionValue(draft, "factionNameMaker")
            ?? source?.factionNameMaker?.defName;
        if (RulePackExists(sourceNameMaker))
        {
            return sourceNameMaker;
        }

        string sourceDefName = draft?.sourceDefName ?? string.Empty;
        string categoryTag = draft?.categoryTag ?? string.Empty;
        if (ContainsText(sourceDefName, "Pirate") || ContainsText(categoryTag, "Pirate"))
        {
            return ExistingRulePackOrFallback("NamerFactionPirate");
        }

        TechLevel techLevel = draft?.techLevel ?? TechLevel.Undefined;
        if (ContainsText(sourceDefName, "Tribe") || ContainsText(categoryTag, "Tribal") || (techLevel != TechLevel.Undefined && techLevel <= TechLevel.Medieval))
        {
            return ExistingRulePackOrFallback("NamerFactionTribal");
        }

        return ExistingRulePackOrFallback("NamerFactionOutlander");
    }

    private static string SettlementNameMakerFor(FactionExportDraft draft)
    {
        FactionDef source = SourceFactionDefFor(draft);
        string sourceNameMaker = OfficialSourceFactionValue(draft, "settlementNameMaker")
            ?? source?.settlementNameMaker?.defName;
        if (RulePackExists(sourceNameMaker))
        {
            return sourceNameMaker;
        }

        if (IsPirateStyle(draft))
        {
            return ExistingRulePackOrFallback("NamerSettlementPirate", "NamerSettlementOutlander");
        }

        if (IsTribalStyle(draft))
        {
            return ExistingRulePackOrFallback("NamerSettlementTribal", "NamerSettlementOutlander");
        }

        return ExistingRulePackOrFallback("NamerSettlementOutlander", "NamerSettlementOutlander");
    }

    private static string SettlementTexturePathFor(FactionExportDraft draft)
    {
        FactionDef source = SourceFactionDefFor(draft);
        string sourceTexturePath = OfficialSourceFactionValue(draft, "settlementTexturePath")
            ?? source?.settlementTexturePath;
        if (TexturePathExists(sourceTexturePath))
        {
            return sourceTexturePath;
        }

        if (IsTribalStyle(draft))
        {
            return "World/WorldObjects/TribalSettlement";
        }

        return "World/WorldObjects/DefaultSettlement";
    }

    private static string PawnSingularFor(FactionExportDraft draft)
    {
        FactionDef source = SourceFactionDefFor(draft);
        string sourcePawnSingular = OfficialSourceFactionValue(draft, "pawnSingular")
            ?? source?.pawnSingular;
        if (!string.IsNullOrWhiteSpace(sourcePawnSingular))
        {
            return sourcePawnSingular;
        }

        if (IsPirateStyle(draft))
        {
            return "pirate";
        }

        return IsTribalStyle(draft) ? "tribesman" : "outlander";
    }

    private static string PawnsPluralFor(FactionExportDraft draft)
    {
        FactionDef source = SourceFactionDefFor(draft);
        string sourcePawnsPlural = OfficialSourceFactionValue(draft, "pawnsPlural")
            ?? source?.pawnsPlural;
        if (!string.IsNullOrWhiteSpace(sourcePawnsPlural))
        {
            return sourcePawnsPlural;
        }

        if (IsPirateStyle(draft))
        {
            return "pirates";
        }

        return IsTribalStyle(draft) ? "tribespeople" : "outlanders";
    }

    private static string LeaderTitleFor(FactionExportDraft draft)
    {
        FactionDef source = SourceFactionDefFor(draft);
        string sourceLeaderTitle = OfficialSourceFactionValue(draft, "leaderTitle")
            ?? source?.leaderTitle;
        if (!string.IsNullOrWhiteSpace(sourceLeaderTitle))
        {
            return sourceLeaderTitle;
        }

        if (IsPirateStyle(draft))
        {
            return "boss";
        }

        return IsTribalStyle(draft) ? "chief" : "leader";
    }

    private static FactionDef SourceFactionDefFor(FactionExportDraft draft)
    {
        return string.IsNullOrWhiteSpace(draft?.sourceDefName)
            ? null
            : DefDatabase<FactionDef>.GetNamedSilentFail(draft.sourceDefName);
    }

    private static string OfficialSourceFactionValue(FactionExportDraft draft, string elementName)
    {
        XElement source = PristineFactionTemplateElement(draft);
        string value = source?.Element(elementName)?.Value?.Trim();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    private static bool IsPirateStyle(FactionExportDraft draft)
    {
        return ContainsText(draft?.sourceDefName, "Pirate") || ContainsText(draft?.categoryTag, "Pirate");
    }

    private static bool IsTribalStyle(FactionExportDraft draft)
    {
        TechLevel techLevel = draft?.techLevel ?? TechLevel.Undefined;
        return ContainsText(draft?.sourceDefName, "Tribe")
            || ContainsText(draft?.categoryTag, "Tribal")
            || (techLevel != TechLevel.Undefined && techLevel <= TechLevel.Medieval);
    }

    private static string ExistingRulePackOrFallback(string preferredDefName, string fallbackDefName = "NamerFactionOutlander")
    {
        return RulePackExists(preferredDefName) ? preferredDefName : fallbackDefName;
    }

    private static bool RulePackExists(string defName)
    {
        return !string.IsNullOrWhiteSpace(defName) && DefDatabase<RulePackDef>.GetNamedSilentFail(defName) != null;
    }

    private static bool TexturePathExists(string path)
    {
        return !string.IsNullOrWhiteSpace(path) && ContentFinder<Texture2D>.Get(path, false) != null;
    }

    private static bool ContainsText(string value, string needle)
    {
        return !string.IsNullOrWhiteSpace(value)
            && value.IndexOf(needle, StringComparison.OrdinalIgnoreCase) >= 0;
    }

}

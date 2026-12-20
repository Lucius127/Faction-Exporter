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
    private static XDocument BuildFactionDefDocument(FactionExportDraft draft, IReadOnlyDictionary<string, PawnKindExportInfo> pawnKindRemaps, IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        XElement factionDef = PristineFactionTemplateElement(draft)
            ?? new XElement("FactionDef", new XAttribute("ParentName", "FactionBase"));
        bool preserveSourceBackstories = SourceFactionBackstoriesMatchDraft(factionDef, draft);
        RemoveAuthoredFactionElements(factionDef, preserveSourceBackstories);
        ApplyLayerSettings(factionDef, draft);
        factionDef.Add(
            new XElement("defName", draft.outputDefName),
            new XElement("label", draft.label),
            new XElement("categoryTag", draft.categoryTag ?? string.Empty),
            new XElement("techLevel", draft.techLevel.ToString()));

        AddTextIfPresent(factionDef, "description", draft.description);
        AddTextIfPresent(factionDef, "factionNameMaker", FactionNameMakerFor(draft));
        AddTextIfPresent(factionDef, "settlementNameMaker", SettlementNameMakerFor(draft));
        AddTextIfPresent(factionDef, "pawnSingular", PawnSingularFor(draft));
        AddTextIfPresent(factionDef, "pawnsPlural", PawnsPluralFor(draft));
        AddTextIfPresent(factionDef, "leaderTitle", LeaderTitleFor(draft));
        AddFixedLeaderKinds(factionDef, draft, rolePawnKinds);

        if (draft.hidden)
        {
            factionDef.Add(new XElement("hidden", "true"));
        }

        if (!draft.humanlikeFaction)
        {
            factionDef.Add(new XElement("humanlikeFaction", "false"));
        }

        if (draft.canMakeRandomly)
        {
            factionDef.Add(new XElement("canMakeRandomly", "true"));
        }

        if (draft.relationMode == FactionRelationMode.Hostile)
        {
            factionDef.Add(new XElement("naturalEnemy", "true"));
        }
        else if (draft.relationMode == FactionRelationMode.PermanentEnemy)
        {
            factionDef.Add(new XElement("permanentEnemy", "true"));
        }
        if (draft.canSiege)
        {
            factionDef.Add(new XElement("canSiege", "true"));
        }
        if (draft.canStageAttacks)
        {
            factionDef.Add(new XElement("canStageAttacks", "true"));
        }

        factionDef.Add(
            new XElement("requiredCountAtGameStart", draft.requiredCountAtGameStart.ToString(CultureInfo.InvariantCulture)),
            new XElement("startingCountAtWorldCreation", draft.startingCountAtWorldCreation.ToString(CultureInfo.InvariantCulture)),
            new XElement("maxConfigurableAtWorldCreation", draft.maxConfigurableAtWorldCreation.ToString(CultureInfo.InvariantCulture)),
            new XElement("settlementGenerationWeight", Number(draft.settlementGenerationWeight)));

        AddTextIfPresent(factionDef, "factionIconPath", draft.factionIconPath);
        AddTextIfPresent(factionDef, "settlementTexturePath", SettlementTexturePathFor(draft));
        AddColorSpectrumIfAny(factionDef, draft.factionIconColors);
        AddTextIfPresent(factionDef, "basicMemberKind", BasicMemberKindFor(rolePawnKinds, pawnKindRemaps, draft.basicMemberKindDefName));
        AddOptionalDefListIfAny<CultureDef>(factionDef, "allowedCultures", draft.allowedCultureDefNames);
        if (ModsConfig.IdeologyActive)
        {
            AddOptionalDefListIfAny<StyleCategoryDef>(factionDef, "styles", draft.styleCategoryDefNames);
            AddOptionalDefListIfAny<MemeDef>(factionDef, "requiredMemes", draft.requiredMemeDefNames);
            AddOptionalDefListIfAny<MemeDef>(factionDef, "allowedMemes", draft.allowedMemeDefNames);
            AddOptionalDefListIfAny<MemeDef>(factionDef, "disallowedMemes", draft.EffectiveDisallowedMemeDefNames);
            AddOptionalDefListIfAny<PreceptDef>(factionDef, "disallowedPrecepts", draft.disallowedPreceptDefNames);
        }
        AddOptionalDefListIfAny<RaidStrategyDef>(factionDef, "disallowedRaidStrategies", draft.disallowedRaidStrategyDefNames);
        if (ModsConfig.BiotechActive) AddXenotypeSetIfAny(factionDef, draft);
        AddBackstoryFilters(factionDef, draft);
        AddOptionalDefListIfAny<TraderKindDef>(factionDef, "baseTraderKinds", draft.baseTraderKindDefNames);
        AddOptionalDefListIfAny<TraderKindDef>(factionDef, "caravanTraderKinds", draft.caravanTraderKindDefNames);
        AddOptionalDefListIfAny<TraderKindDef>(factionDef, "visitorTraderKinds", draft.visitorTraderKindDefNames);
        AddOptionalDefListIfAny<TraderKindDef>(factionDef, "orbitalTraderKinds", draft.orbitalTraderKindDefNames);
        AddHighPawnCostCurve(factionDef);
        if (draft.pawnGroups.Count > 0)
        {
            AddPawnGroupMakersIfAny(factionDef, draft, pawnKindRemaps, rolePawnKinds);
        }
        else if (rolePawnKinds != null && rolePawnKinds.Count > 0)
        {
            AddGeneratedPawnGroupMakers(factionDef, draft, rolePawnKinds);
        }

        List<XElement> customTraders = CustomTraderDefs(draft, factionDef).ToList();
        return new XDocument(new XDeclaration("1.0", "utf-8", null), new XElement("Defs", factionDef, customTraders));
    }

    private static XElement PristineFactionTemplateElement(FactionExportDraft draft)
    {
        string sourceDefName = draft?.sourceDefName?.Trim();
        return !string.IsNullOrWhiteSpace(sourceDefName)
            && !draft.IsBlankTemplate
            && OfficialVanillaDefXml.HasFactionDef(sourceDefName)
                ? OfficialVanillaDefXml.GetFactionDef(sourceDefName)
                : null;
    }

    private static void RemoveAuthoredFactionElements(XElement factionDef, bool preserveSourceBackstories)
    {
        string[] elementNames =
        {
            "defName", "label", "fixedName", "description", "categoryTag", "techLevel",
            "factionNameMaker", "settlementNameMaker", "pawnSingular", "pawnsPlural", "leaderTitle", "fixedLeaderKinds",
            "hidden", "humanlikeFaction", "canMakeRandomly", "mustStartOneEnemy", "naturalEnemy", "permanentEnemy",
            "permanentEnemyToEveryoneExceptPlayer", "permanentEnemyToEveryoneExcept",
            "canSiege", "canStageAttacks", "requiredCountAtGameStart", "startingCountAtWorldCreation",
            "maxConfigurableAtWorldCreation", "settlementGenerationWeight", "factionIconPath",
            "settlementTexturePath", "colorSpectrum", "basicMemberKind", "allowedCultures", "styles",
            "requiredMemes", "allowedMemes", "disallowedMemes", "disallowedPrecepts",
            "disallowedRaidStrategies", "xenotypeSet", "backstoryFilters", "backstoryCategories",
            "baseTraderKinds", "caravanTraderKinds", "visitorTraderKinds", "orbitalTraderKinds",
            "pawnGroupMakers"
        };
        foreach (string elementName in elementNames)
        {
            if (preserveSourceBackstories
                && (string.Equals(elementName, "backstoryFilters", StringComparison.Ordinal)
                    || string.Equals(elementName, "backstoryCategories", StringComparison.Ordinal)))
            {
                continue;
            }
            factionDef.Elements(elementName).Remove();
        }
    }

    private static void AddFixedLeaderKinds(
        XElement factionDef,
        FactionExportDraft draft,
        IReadOnlyList<PawnKindExportInfo> rolePawnKinds)
    {
        if (draft?.fixedLeaderRoleBindings == null || draft.fixedLeaderRoleBindings.Count == 0)
        {
            return;
        }

        XElement fixedLeaderKinds = new XElement("fixedLeaderKinds");
        for (int i = 0; i < draft.fixedLeaderRoleBindings.Count; i++)
        {
            FixedLeaderRoleBindingDraft binding = draft.fixedLeaderRoleBindings[i];
            string roleId = binding?.roleId?.Trim() ?? string.Empty;
            List<PawnKindExportInfo> matches = (rolePawnKinds ?? Array.Empty<PawnKindExportInfo>())
                .Where(info => info != null
                    && string.Equals(info.RoleId, roleId, StringComparison.OrdinalIgnoreCase))
                .ToList();
            if (string.IsNullOrWhiteSpace(roleId) || matches.Count != 1)
            {
                string sourceDefName = binding?.sourcePawnKindDefName?.Trim() ?? string.Empty;
                throw new InvalidOperationException(
                    "Fixed leader " + (i + 1) + " (" + sourceDefName + ") needs one assigned pawn type.");
            }

            fixedLeaderKinds.Add(new XElement("li", matches[0].GeneratedDefName));
        }
        factionDef.Add(fixedLeaderKinds);
    }

}

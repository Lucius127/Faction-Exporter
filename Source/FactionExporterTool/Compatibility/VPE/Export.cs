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
    private static void AddVpePsycastOverrideIfNeeded(XElement pawnKindDef, PawnKindExportInfo pawnKind)
    {
        if (!pawnKind.VpePsycastsEnabled)
        {
            return;
        }

        XElement modExtensions = pawnKindDef.Element("modExtensions");
        if (modExtensions == null)
        {
            modExtensions = new XElement("modExtensions");
            pawnKindDef.Add(modExtensions);
        }

        modExtensions.Elements("li")
            .Where(element => string.Equals(
                element.Attribute("Class")?.Value,
                VpeCompatibility.PawnKindExtensionClassName,
                StringComparison.Ordinal))
            .Remove();

        XElement extension = new XElement(
            "li",
            new XAttribute("MayRequire", VpeCompatibility.PackageId),
            new XAttribute("Class", VpeCompatibility.PawnKindExtensionClassName),
            new XElement("implantDef", "VPE_PsycastAbilityImplant"),
            new XElement("initialLevel", Math.Max(1, pawnKind.VpePsylinkLevel).ToString(CultureInfo.InvariantCulture)));

        List<string> abilityDefNames = pawnKind.VpeAbilityDefNames
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        if (abilityDefNames.Count > 0)
        {
            extension.Add(new XElement(
                "giveAbilities",
                abilityDefNames.Select(VpeAbilityReferenceElement)));
        }

        List<string> pathDefNames = pawnKind.VpePathDefNames
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
        string unlockValue = "1~" + Math.Max(1, pawnKind.VpePsylinkLevel).ToString(CultureInfo.InvariantCulture) + "|0";
        extension.Add(new XElement(
            "unlockedPaths",
            pathDefNames.Select(defName => VpePathReferenceElement(defName, unlockValue))));

        modExtensions.Add(extension);
    }

    private static XElement VpeAbilityReferenceElement(string defName)
    {
        VpeAbilityInfo info = VpeCompatibility.AbilityNamed(defName);
        string packageId = string.IsNullOrWhiteSpace(info?.PackageId) ? VpeCompatibility.PackageId : info.PackageId;
        return new XElement(
            "li",
            new XAttribute("MayRequire", packageId),
            defName);
    }

    private static XElement VpePathReferenceElement(string defName, string unlockValue)
    {
        VpePathInfo info = VpeCompatibility.PathNamed(defName);
        string packageId = string.IsNullOrWhiteSpace(info?.PackageId) ? VpeCompatibility.PackageId : info.PackageId;
        return new XElement(
            defName,
            new XAttribute("MayRequire", packageId),
            unlockValue);
    }

    private static XElement PsycastTitleElement(string elementName, string defName)
    {
        return new XElement(elementName,
            new XAttribute("MayRequire", "Ludeon.RimWorld.Royalty"),
            defName);
    }

    private static void SetElementValue(XElement parent, string elementName, string value)
    {
        XElement element = parent.Element(elementName);
        if (element == null)
        {
            parent.Add(new XElement(elementName, value ?? string.Empty));
        }
        else
        {
            element.Value = value ?? string.Empty;
        }
    }

    private static string ParentNameForSource(string sourceDefName)
    {
        return sourceDefName switch
        {
            "OutlanderCivil" => "OutlanderFactionBase",
            "OutlanderRough" => "OutlanderRoughBase",
            "TribeCivil" => "TribeBase",
            "TribeRough" => "TribeRoughBase",
            "TribeSavage" => "TribeSavageBase",
            "Pirate" => "PirateBandBase",
            "TradersGuild" => "TradersGuild",
            _ => "FactionBase",
        };
    }

    internal static string BasicMemberKindForRuntime(IReadOnlyList<PawnKindExportInfo> rolePawnKinds, string fallbackDefName)
    {
        return BasicMemberKindFor(rolePawnKinds, null, fallbackDefName);
    }

    private static string BasicMemberKindFor(IReadOnlyList<PawnKindExportInfo> rolePawnKinds, IReadOnlyDictionary<string, PawnKindExportInfo> pawnKindRemaps, string fallbackDefName)
    {
        string remappedFallback = RemappedPawnKindDefName(fallbackDefName, pawnKindRemaps);
        if (!string.Equals(remappedFallback, fallbackDefName, StringComparison.OrdinalIgnoreCase))
        {
            return remappedFallback;
        }

        List<PawnKindExportInfo> standardRolePawnKinds = rolePawnKinds?
            .Where(info => !IsGeneratedTraderPawnKind(info))
            .ToList();
        PawnKindExportInfo selected = standardRolePawnKinds?
            .FirstOrDefault(info => !FactionTechPreset.IsCombatPawnType(info.PawnType))
            ?? standardRolePawnKinds?.FirstOrDefault();
        if (selected != null)
        {
            return selected.GeneratedDefName;
        }

        return remappedFallback;
    }

    private static void AddXenotypeSetIfAny(XElement factionDef, FactionExportDraft draft)
    {
        List<XenotypeChanceDraft> xenotypes = draft.xenotypeChances
            .Where(chance => !string.IsNullOrWhiteSpace(chance.xenotypeDefName) && !string.Equals(chance.xenotypeDefName, "Baseliner", StringComparison.OrdinalIgnoreCase) && chance.chance > 0f)
            .ToList();

        if (xenotypes.Count == 0)
        {
            return;
        }

        factionDef.Add(new XElement(
            "xenotypeSet",
            new XAttribute("Inherit", "False"),
            new XElement("xenotypeChances",
                xenotypes.Select(XenotypeChanceElement))));
    }

    private static XElement XenotypeChanceElement(XenotypeChanceDraft chance)
    {
        XElement item = new XElement(chance.xenotypeDefName, Number(chance.chance));
        XenotypeDef def = DefDatabase<XenotypeDef>.GetNamedSilentFail(chance.xenotypeDefName);
        string packageId = CanonicalPackageId(def?.modContentPack);
        if (!IsIgnoredOptionalProviderPackage(packageId))
        {
            item.Add(new XAttribute("MayRequire", packageId));
        }
        return item;
    }

}

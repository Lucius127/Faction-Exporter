using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Xml;
using System.Xml.Linq;
using RimWorld;
using Verse;

namespace FactionExporterTool;

internal static partial class OfficialVanillaDefXml
{
    private const string FactionDefElementName = "FactionDef";

    private const string PawnKindDefElementName = "PawnKindDef";

    private static readonly object CacheLock = new object();

    private static readonly HashSet<string> OfficialDuplicateNodeFieldNames = BuildOfficialDuplicateNodeFieldNames();

    private static string cachedSignature;

    private static OfficialXmlIndex cachedIndex;

    internal static XElement GetFactionDef(string defName)
    {
        return GetDef(FactionDefElementName, defName);
    }

    internal static bool HasFactionDef(string defName)
    {
        return HasDef(FactionDefElementName, defName);
    }

    internal static XElement GetPawnKindDef(string defName)
    {
        return GetDef(PawnKindDefElementName, defName);
    }

    internal static bool HasPawnKindDef(string defName)
    {
        return HasDef(PawnKindDefElementName, defName);
    }

    private static XElement GetDef(string elementName, string defName)
    {
        if (string.IsNullOrWhiteSpace(defName))
        {
            throw new ArgumentException("Base-game definition ID is missing.", nameof(defName));
        }

        lock (CacheLock)
        {
            List<ModContentPack> packs = ActiveOfficialPacks();
            string signature = CacheSignature(packs);
            if (cachedIndex == null || !string.Equals(cachedSignature, signature, StringComparison.Ordinal))
            {
                cachedIndex = OfficialXmlIndex.Build(packs);
                cachedSignature = signature;
            }

            return cachedIndex.GetResolvedDef(elementName, defName);
        }
    }

    private static bool HasDef(string elementName, string defName)
    {
        if (string.IsNullOrWhiteSpace(defName))
        {
            return false;
        }

        lock (CacheLock)
        {
            List<ModContentPack> packs = ActiveOfficialPacks();
            string signature = CacheSignature(packs);
            if (cachedIndex == null || !string.Equals(cachedSignature, signature, StringComparison.Ordinal))
            {
                cachedIndex = OfficialXmlIndex.Build(packs);
                cachedSignature = signature;
            }

            return cachedIndex.HasDef(elementName, defName);
        }
    }

    private static List<ModContentPack> ActiveOfficialPacks()
    {
        HashSet<string> productPackageIds = new HashSet<string>(
            ModContentPack.ProductPackageIDs,
            StringComparer.OrdinalIgnoreCase);
        List<ModContentPack> packs = LoadedModManager.RunningMods
            .Where(pack => pack != null
                && pack.IsOfficialMod
                && !string.IsNullOrWhiteSpace(pack.PackageId)
                && productPackageIds.Contains(pack.PackageId))
            .OrderBy(pack => pack.loadOrder)
            .ToList();

        if (!packs.Any(pack => string.Equals(
                pack.PackageId,
                ModContentPack.CoreModPackageId,
                StringComparison.OrdinalIgnoreCase)))
        {
            throw new InvalidOperationException("RimWorld Core files were not found.");
        }

        return packs;
    }

    private static string CacheSignature(IEnumerable<ModContentPack> packs)
    {
        return VersionControl.CurrentVersionString + "|" + string.Join(
            "|",
            packs.Select(pack => pack.PackageId
                + ":" + pack.loadOrder
                + ":" + string.Join(">", pack.foldersToLoadDescendingOrder ?? new List<string>())));
    }

    private static HashSet<string> BuildOfficialDuplicateNodeFieldNames()
    {
        HashSet<string> names = new HashSet<string>(StringComparer.Ordinal);
        foreach (Type type in typeof(Def).Assembly.GetTypes())
        {
            foreach (FieldInfo field in type.GetFields())
            {
                if (field.IsDefined(typeof(XmlInheritanceAllowDuplicateNodes), false))
                {
                    names.Add(field.Name);
                }
            }
        }

        return names;
    }
}

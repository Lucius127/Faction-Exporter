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
    private static string PreferredDownloadUrl(string existing, string added, bool steamWorkshopUrl)
    {
        Func<string, bool> isReliable = steamWorkshopUrl
            ? IsReliableSteamWorkshopUrl
            : IsReliableDownloadUrl;
        if (isReliable(existing))
        {
            return existing;
        }

        if (isReliable(added))
        {
            return added;
        }

        return string.IsNullOrWhiteSpace(existing) ? added : existing;
    }

    private static bool IsLocalOnlyDependency(DependencyInfo dependency)
    {
        return dependency.RequiresDownloadLocationValidation
            && !IsReliableSteamWorkshopUrl(dependency.SteamWorkshopUrl)
            && !IsReliableDownloadUrl(dependency.DownloadUrl);
    }

    private static string LocalDependencyWarning(DependencyInfo dependency)
    {
        return dependency.DisplayName + " is required but has no download link.";
    }

    private static bool IsReliableSteamWorkshopUrl(string value)
    {
        if (!Uri.TryCreate(value, UriKind.Absolute, out Uri uri))
        {
            return false;
        }

        return string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
            || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase)
            || (string.Equals(uri.Scheme, "steam", StringComparison.OrdinalIgnoreCase)
                && string.Equals(uri.Host, "url", StringComparison.OrdinalIgnoreCase)
                && uri.AbsolutePath.StartsWith(
                    "/CommunityFilePage/",
                    StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsReliableDownloadUrl(string value)
    {
        return Uri.TryCreate(value, UriKind.Absolute, out Uri uri)
            && (string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase)
                || string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase));
    }

    private static string SteamWorkshopUrlFor(ModContentPack pack)
    {
        string rootDir = pack?.RootDir;
        if (string.IsNullOrWhiteSpace(rootDir))
        {
            return null;
        }

        string publishedFilePath = Path.Combine(rootDir, "About", "PublishedFileId.txt");
        if (!File.Exists(publishedFilePath))
        {
            return null;
        }

        string raw = File.ReadAllText(publishedFilePath)?.Trim();
        return ulong.TryParse(raw, out ulong id) && id > 0UL
            ? "https://steamcommunity.com/sharedfiles/filedetails/?id=" + id.ToString(CultureInfo.InvariantCulture)
            : null;
    }

    private static void AddFactionIconDependency(FactionExportDraft draft, string factionIconPath, Action<ModContentPack> addPack)
    {
        if (string.IsNullOrWhiteSpace(factionIconPath))
        {
            return;
        }

        FactionDef draftSource = SourceFactionDefFor(draft);
        if (draftSource != null
            && string.Equals(draftSource.factionIconPath, factionIconPath, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(draftSource.modContentPack?.PackageId, ExportModPackageId, StringComparison.OrdinalIgnoreCase))
        {
            addPack(draftSource.modContentPack);
            return;
        }

        FactionDef source = DefDatabase<FactionDef>.AllDefsListForReading
            .FirstOrDefault(def => def != null
                && !string.Equals(def.modContentPack?.PackageId, ExportModPackageId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(def.factionIconPath, factionIconPath, StringComparison.OrdinalIgnoreCase));
        if (source != null)
        {
            addPack(source.modContentPack);
            return;
        }

        IdeoIconDef ideologyIcon = DefDatabase<IdeoIconDef>.AllDefsListForReading
            .FirstOrDefault(def => def != null
                && !string.Equals(def.modContentPack?.PackageId, ExportModPackageId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(def.iconPath, factionIconPath, StringComparison.OrdinalIgnoreCase));
        if (ideologyIcon != null)
        {
            addPack(ideologyIcon.modContentPack);
        }
    }

    private static void AddSettlementTextureDependency(FactionExportDraft draft, string settlementTexturePath, Action<ModContentPack> addPack)
    {
        if (string.IsNullOrWhiteSpace(settlementTexturePath))
        {
            return;
        }

        FactionDef source = SourceFactionDefFor(draft);
        if (source != null
            && string.Equals(source.settlementTexturePath, settlementTexturePath, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(source.modContentPack?.PackageId, ExportModPackageId, StringComparison.OrdinalIgnoreCase))
        {
            addPack(source.modContentPack);
            return;
        }

        FactionDef matchingFaction = DefDatabase<FactionDef>.AllDefsListForReading
            .FirstOrDefault(def => def != null
                && !string.Equals(def.modContentPack?.PackageId, ExportModPackageId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(def.settlementTexturePath, settlementTexturePath, StringComparison.OrdinalIgnoreCase));
        if (matchingFaction != null)
        {
            addPack(matchingFaction.modContentPack);
        }
    }

    private static void AddDefPacks<T>(IEnumerable<string> defNames, Action<ModContentPack> addPack)
        where T : Def
    {
        foreach (string defName in defNames)
        {
            AddDefPack<T>(defName, addPack);
        }
    }

    private static void AddDefPack<T>(string defName, Action<ModContentPack> addPack)
        where T : Def
    {
        if (string.IsNullOrWhiteSpace(defName))
        {
            return;
        }

        T def = DefDatabase<T>.GetNamedSilentFail(defName);
        if (def != null)
        {
            addPack(def.modContentPack);
        }
    }

}

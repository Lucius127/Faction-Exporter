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
    private Texture2D DraftFactionIconTexture()
    {
        return FactionIconTexture(draft?.factionIconPath);
    }

    private FactionDef SourceFactionDefForDraft()
    {
        return string.IsNullOrWhiteSpace(draft?.sourceDefName)
            ? null
            : DefDatabase<FactionDef>.GetNamedSilentFail(draft.sourceDefName);
    }

    private static List<IconChoice> GetAvailableFactionIcons()
    {
        if (cachedAvailableFactionIcons != null)
        {
            return cachedAvailableFactionIcons;
        }

        cachedAvailableFactionIcons = DefDatabase<FactionDef>.AllDefsListForReading
            .Where(def => def != null
                && !def.factionIconPath.NullOrEmpty()
                && FactionIconTexture(def.factionIconPath) != null)
            .GroupBy(def => def.factionIconPath, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.OrderBy(def => def.defName).First())
            .OrderBy(def => def.LabelCap.ToString())
            .ThenBy(def => def.defName)
            .Select(def => new IconChoice(
                def.factionIconPath,
                def.LabelCap.ToString(),
                ModSourceLabel(def.modContentPack)))
            .ToList();
        return cachedAvailableFactionIcons;
    }

    private static List<IconChoice> GetAvailableIdeologyIcons()
    {
        if (cachedAvailableIdeologyIcons != null)
        {
            return cachedAvailableIdeologyIcons;
        }

        cachedAvailableIdeologyIcons = !ModsConfig.IdeologyActive
            ? new List<IconChoice>()
            : DefDatabase<IdeoIconDef>.AllDefsListForReading
                .Where(def => def != null
                    && !def.iconPath.NullOrEmpty()
                    && FactionIconTexture(def.iconPath) != null)
                .GroupBy(def => def.iconPath, StringComparer.OrdinalIgnoreCase)
                .Select(group => group.OrderBy(def => def.defName).First())
                .OrderBy(def => def.LabelCap.ToString())
                .ThenBy(def => def.defName)
                .Select(def => new IconChoice(
                    def.iconPath,
                    def.LabelCap.ToString(),
                    ModSourceLabel(def.modContentPack)))
                .ToList();
        return cachedAvailableIdeologyIcons;
    }

    private static Texture2D FactionIconTexture(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        if (!FactionIconTextureCache.TryGetValue(path, out Texture2D texture))
        {
            texture = ContentFinder<Texture2D>.Get(path, false);
            FactionIconTextureCache[path] = texture;
        }

        return texture;
    }
}

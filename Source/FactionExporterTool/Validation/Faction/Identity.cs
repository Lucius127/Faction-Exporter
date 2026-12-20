using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateIdentity(List<FactionValidationIssue> issues, FactionExportDraft draft)
    {
        string defName = draft.outputDefName ?? string.Empty;
        if (draft.IsExportUpdate && (!FactionExportXmlWriter.IsExportFolderName(draft.exportedFolderName)
            || draft.exportedPackageId?.StartsWith("export.", StringComparison.OrdinalIgnoreCase) != true
            || string.IsNullOrEmpty(draft.exportedDefName)))
            AddError(issues, "identity.export.link_invalid", FactionValidationArea.Identity,
                "The saved export link is invalid. Open the faction through Edit exported faction.");
        if (draft.IsExportUpdate && !string.Equals(draft.outputDefName, draft.exportedDefName, StringComparison.Ordinal))
            AddError(issues, "identity.export.id_changed", FactionValidationArea.Identity,
                "Create a copy to use a different faction ID.");
        string idError = FactionIdError(defName);
        if (idError != null)
        {
            AddError(issues, string.IsNullOrWhiteSpace(defName) ? "identity.def_name.required" : "identity.def_name.invalid",
                FactionValidationArea.Identity, idError);
        }
        else
        {
            IEnumerable<FactionDef> loadedFactions = LoadedModManager.RunningModsListForReading
                .SelectMany(pack => pack.AllDefs).OfType<FactionDef>()
                .Concat(DefDatabase<FactionDef>.AllDefsListForReading);
            foreach (ModContentPack owner in loadedFactions.Where(def => def.defName == defName)
                .Select(def => def.modContentPack).Distinct())
            {
                if (FactionExportXmlWriter.IsUpdatingFactionExport(owner, draft)) continue;
                string modName = owner?.Name ?? "another enabled mod";
                AddWarning(
                    issues,
                    "identity.def_name.collision",
                    FactionValidationArea.Identity,
                    "Faction ID '" + defName + "' is already used by " + modName
                    + ". Choose a different faction ID to use both factions, or enable only one of the two mods.");
            }
        }

        if (string.IsNullOrWhiteSpace(draft.label))
        {
            AddError(issues, "identity.label.required", FactionValidationArea.Identity, "Enter a faction name.");
        }

        if (draft.techLevel == TechLevel.Undefined)
        {
            AddError(issues, "identity.tech_level.required", FactionValidationArea.Identity, "Choose a tech level.");
        }

        if (!IsFiniteNonNegative(draft.settlementGenerationWeight))
        {
            AddError(
                issues,
                "identity.settlement_weight.invalid",
                FactionValidationArea.Identity,
                "Settlement weight must be 0 or more.");
        }

        if (draft.requiredCountAtGameStart < 0
            || draft.startingCountAtWorldCreation < 0
            || draft.maxConfigurableAtWorldCreation < -1)
        {
            AddError(
                issues,
                "identity.world_count.invalid",
                FactionValidationArea.Identity,
                "Faction counts must be 0 or higher. Maximum factions also accepts -1.");
        }

        if (!string.IsNullOrWhiteSpace(draft.factionIconPath)
            && ContentFinder<Texture2D>.Get(draft.factionIconPath, false) == null)
        {
            AddError(
                issues,
                "icon.path.missing",
                FactionValidationArea.Icon,
                "Faction icon is missing: " + draft.factionIconPath + ".");
        }
        if (draft.ApparelPalette.Any(color => !IsFiniteNonNegative(color.r) || color.r > 1f
            || !IsFiniteNonNegative(color.g) || color.g > 1f || !IsFiniteNonNegative(color.b) || color.b > 1f))
        {
            AddError(issues, "apparel.palette.invalid", FactionValidationArea.Identity, "Choose valid colors for the clothing palette.");
        }
    }

    internal static string FactionIdError(string defName)
    {
        if (string.IsNullOrWhiteSpace(defName)) return "Enter a faction ID.";
        if (char.IsWhiteSpace(defName[0]) || char.IsWhiteSpace(defName[defName.Length - 1]))
            return "Remove whitespace from the beginning or end of the faction ID.";
        foreach (char character in defName)
            if (!(character >= 'A' && character <= 'Z' || character >= 'a' && character <= 'z'
                || character >= '0' && character <= '9' || character == '_' || character == '-'))
                return "Faction ID can use only A-Z, a-z, 0-9, underscores (_), and hyphens (-).";
        if (defName == "null" || defName == "UnnamedDef")
            return "RimWorld reserves that faction ID. Choose a different ID.";
        if (string.Equals(defName, "CON", StringComparison.OrdinalIgnoreCase)
            || string.Equals(defName, "PRN", StringComparison.OrdinalIgnoreCase)
            || string.Equals(defName, "AUX", StringComparison.OrdinalIgnoreCase)
            || string.Equals(defName, "NUL", StringComparison.OrdinalIgnoreCase)
            || defName.Length == 4 && defName[3] >= '1' && defName[3] <= '9'
                && (defName.StartsWith("COM", StringComparison.OrdinalIgnoreCase)
                    || defName.StartsWith("LPT", StringComparison.OrdinalIgnoreCase)))
            return "Windows reserves that faction ID as a filename. Choose a different ID.";
        return null;
    }

}

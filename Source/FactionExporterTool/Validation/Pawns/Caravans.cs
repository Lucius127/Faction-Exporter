using System;
using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateCaravanPawns(List<FactionValidationIssue> issues, FactionExportDraft draft)
    {
        if (!draft.HasCaravanStock) return;
        XDocument document = FactionExportXmlWriter.FactionDocumentForValidation(draft, out List<FactionExportXmlWriter.PawnKindExportInfo> roles);
        ValidateCaravanRoster(issues, document, roles);
    }

    private static void ValidateCaravanRoster(List<FactionValidationIssue> issues, XDocument document,
        IReadOnlyList<FactionExportXmlWriter.PawnKindExportInfo> roles)
    {
        Dictionary<string, FactionExportXmlWriter.PawnKindExportInfo> generated = roles.ToDictionary(role => role.GeneratedDefName, StringComparer.Ordinal);
        List<List<ThingDef>> carrierGroups = new List<List<ThingDef>>();
        bool hasTraders = false;
        bool invalidTraders = false;
        bool invalidCarriers = false;
        foreach (XElement group in document.Descendants("pawnGroupMakers").Elements("li")
            .Where(group => group.Element("kindDef")?.Value == "Trader"
                && (group.Element("commonality") == null || PositiveLayerWeight(group.Element("commonality")))
                && (group.Element("maxTotalPoints") == null || PositiveLayerWeight(group.Element("maxTotalPoints")))))
        {
            List<XElement> traders = group.Elements("traders").Elements().ToList();
            if (!traders.Any(PositiveLayerWeight) || traders.Any(entry =>
            {
                PawnKindDef source = CaravanSource(entry.Name.LocalName, generated, out bool isTrader);
                return source?.race?.race?.Humanlike != true || !isTrader;
            }))
            {
                invalidTraders = true;
                continue;
            }
            hasTraders = true;
            List<XElement> carriers = group.Elements("carriers").Elements().ToList();
            if (carriers.Any(entry => CaravanSource(entry.Name.LocalName, generated, out _)?.race?.race?.packAnimal != true))
            {
                invalidCarriers = true;
                continue;
            }
            List<ThingDef> races = carriers.Where(PositiveLayerWeight)
                .Select(entry => CaravanSource(entry.Name.LocalName, generated, out _)?.race).Where(race => race != null).Distinct().ToList();
            if (races.Count > 0) carrierGroups.Add(races);
            else invalidCarriers = true;
        }
        if (!hasTraders || invalidTraders)
        {
            AddError(issues, "trade.caravan.traders_unavailable", FactionValidationArea.Trade,
                "A caravan group has no usable trader pawn pool. Add a Trader pawn type with a positive selection weight.");
            return;
        }
        if (carrierGroups.Count == 0 || invalidCarriers)
        {
            AddError(issues, "trade.caravan.carriers_unavailable", FactionValidationArea.Trade,
                "A caravan group has no usable pack animals. Choose pack animals in Trade.");
            return;
        }
        List<BiomeDef> destinations = CaravanAnimals.Destinations.ToList();
        List<ThingDef> unusable = carrierGroups.Where(races => !destinations.Any(biome => races.Any(biome.IsPackAnimalAllowed)))
            .SelectMany(races => races).Distinct().ToList();
        if (unusable.Count > 0)
        {
            AddError(issues, "trade.caravan.no_destinations", FactionValidationArea.Trade,
                "A caravan group cannot arrive in any settlement biome with its selected pack animals: "
                + string.Join(", ", unusable.Select(race => race.LabelCap.ToString()))
                + ". Choose compatible pack animals in Trade.");
            return;
        }
        List<string> uncovered = destinations
            .Where(biome => !carrierGroups.Any(races => races.Any(biome.IsPackAnimalAllowed)))
            .Select(biome => biome.LabelCap.ToString()).OrderBy(label => label).ToList();
        if (uncovered.Count > 0)
            AddWarning(issues, "trade.caravan.biomes_unavailable", FactionValidationArea.Trade,
                "Caravans cannot arrive in these biomes because none of their pack animals are allowed: " + string.Join(", ", uncovered) + ". Choose additional pack animals to cover those destinations.");
    }

    private static PawnKindDef CaravanSource(string name,
        IReadOnlyDictionary<string, FactionExportXmlWriter.PawnKindExportInfo> generated, out bool trader)
    {
        generated.TryGetValue(name, out FactionExportXmlWriter.PawnKindExportInfo role);
        PawnKindDef source = DefDatabase<PawnKindDef>.GetNamedSilentFail(role?.SourceDefName ?? name);
        trader = role?.IsGeneratedTrader == true || string.Equals(role?.PawnType, "Trader", StringComparison.OrdinalIgnoreCase) || source?.trader == true;
        return source;
    }
}

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Xml.Linq;
using RimWorld;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftValidator
{
    private static void ValidateLayers(List<FactionValidationIssue> issues, FactionExportDraft draft)
    {
        if (!Enum.IsDefined(typeof(FactionSettlementLocation), draft.settlementLocation)
            || !Enum.IsDefined(typeof(FactionArrivalLocation), draft.arrivalLocation)
            || !Enum.IsDefined(typeof(FactionArrivalLocation), draft.neutralArrivalLocation))
        {
            AddError(issues, "behavior.location.invalid", FactionValidationArea.Behavior, "Choose valid settlement and arrival locations.");
            return;
        }
        XElement settings = FactionExportXmlWriter.EffectiveLayerSettings(draft);
        bool needsOrbit = FactionExportXmlWriter.RequiresOrbit(settings)
            || draft.neutralArrivalLocation == FactionArrivalLocation.Orbit || draft.neutralArrivalLocation == FactionArrivalLocation.Both;
        if (needsOrbit && (!ModsConfig.OdysseyActive || DefDatabase<PlanetLayerDef>.GetNamedSilentFail("Orbit") == null))
            AddError(issues, "behavior.location.odyssey", FactionValidationArea.Behavior, "Orbit requires active Odyssey content. Enable Odyssey or change the location settings.");

        if (draft.neutralArrivalLocation != FactionArrivalLocation.Template)
        {
            foreach (string layer in settings.Element("neutralArrivalLayerWhitelist").Elements("li").Select(item => item.Value))
                if (!FactionExportXmlWriter.LayerListAllows(settings, "arrivalLayer", layer, layer == "Surface"))
                    AddError(issues, "behavior.location.neutral_blocked", FactionValidationArea.Behavior,
                        "Neutral arrivals on " + (layer == "Surface" ? "ground" : "orbit") + " are blocked by general arrivals. Allow that destination in general arrivals or change neutral arrivals.");
        }

        PlanetLayerDef orbit = DefDatabase<PlanetLayerDef>.GetNamedSilentFail("Orbit");
        if (orbit != null && FactionExportXmlWriter.LayerListAllows(settings, "arrivalLayer", "Orbit", false)
            && !DefDatabase<PawnsArrivalModeDef>.AllDefsListForReading.Any(mode => ArrivalModeAllowsOrbit(mode, orbit, settings)))
            AddWarning(issues, "behavior.location.arrival_modes", FactionValidationArea.Behavior,
                "Orbit is allowed, but no loaded arrival method fits both the faction's arrival-method rules and the orbit layer. Orbital raids may be unavailable.");
    }

    private static bool ArrivalModeAllowsOrbit(PawnsArrivalModeDef mode, PlanetLayerDef orbit, XElement settings)
    {
        return mode.workerClass != null
            && FactionExportXmlWriter.LayerListAllows(settings, "arrivalMode", mode.defName, true)
            && (mode.layerBlacklist.NullOrEmpty() || !mode.layerBlacklist.Contains(orbit))
            && (mode.layerWhitelist.NullOrEmpty() ? !orbit.onlyAllowWhitelistedArrivalModes : mode.layerWhitelist.Contains(orbit));
    }

    private static void ValidateOrbitalSettlementPawns(List<FactionValidationIssue> issues, FactionExportDraft draft)
    {
        if (draft.hidden || !FactionExportXmlWriter.LayerListAllows(FactionExportXmlWriter.EffectiveLayerSettings(draft), "layer", "Orbit", false)) return;
        XDocument document = FactionExportXmlWriter.FactionDocumentForValidation(draft);
        bool usable = document.Descendants("pawnGroupMakers").Elements("li")
            .Any(group => group.Element("kindDef")?.Value == "Settlement"
                && PositiveLayerWeight(group.Element("commonality"))
                && group.Elements("options").Elements().Any(PositiveLayerWeight));
        if (!usable)
            AddError(issues, "behavior.location.settlement_pawns", FactionValidationArea.Behavior,
                "Orbital settlements need a Settlement pawn group with positive-weight pawns. Add a non-trader pawn type or use a template with settlement pawns.");
    }

    private static bool PositiveLayerWeight(XElement element)
    {
        return float.TryParse(element?.Value, NumberStyles.Float, CultureInfo.InvariantCulture, out float weight)
            && IsFiniteNonNegative(weight) && weight > 0f;
    }
}

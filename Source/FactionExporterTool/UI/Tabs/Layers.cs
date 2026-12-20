using System;
using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow : Window
{
    private const string SettlementLocationHelp = "Where settlements are generated in new worlds. Orbit uses Odyssey's orbital platforms and requires settlement pawns. This does not move existing settlements.";
    private const string ArrivalLocationHelp = "General arrivals include raids. Neutral visitors and traders must also be allowed by general arrivals. These controls do not change orbital trade ships, arrival methods, or raid strategies.";
    private const string LayerDefaultsHelp = "Template default keeps the source faction's rules. Orbit requires Odyssey. Check space equipment and arrival methods before using pawns in orbit.";
    private const string ArrivalOverlapNote = "Visitors and traders must also be allowed by raids and arrivals.";
    private const string OrbitEquipmentNote = "Orbit requires Odyssey and pawns equipped for space.";

    private void DrawLayerSettings(float width, ref float y)
    {
        DrawBehaviorChoice(width, ref y, "Settlements", SettlementLocationLabel(draft.settlementLocation), ShowSettlementLocationMenu);
        TooltipHandler.TipRegion(new Rect(0f, y - 34f, width, 28f), SettlementLocationHelp + "\n\n" + LayerDefaultsHelp);
        DrawBehaviorChoice(width, ref y, "Raids and arrivals", ArrivalLocationLabel(draft.arrivalLocation), ShowArrivalLocationMenu);
        TooltipHandler.TipRegion(new Rect(0f, y - 34f, width, 28f), ArrivalLocationHelp + "\n\n" + LayerDefaultsHelp);
        DrawBehaviorChoice(width, ref y, "Visitors and traders", ArrivalLocationLabel(draft.neutralArrivalLocation), ShowNeutralArrivalLocationMenu);
        TooltipHandler.TipRegion(new Rect(0f, y - 34f, width, 28f), "Where neutral visitors and traders can arrive.\n\n" + ArrivalLocationHelp + "\n\n" + LayerDefaultsHelp);
        DrawBehaviorHelp(width, ref y, ArrivalOverlapNote);
        if (UsesOrbitalLocations) DrawBehaviorHelp(width, ref y, OrbitEquipmentNote);
    }

    private float LayerSettingsHeight(float width)
    {
        return 3f * 34f + WrappedTextHeight(ArrivalOverlapNote, width) + 8f
            + (UsesOrbitalLocations ? WrappedTextHeight(OrbitEquipmentNote, width) + 8f : 0f);
    }

    private bool UsesOrbitalLocations => draft.settlementLocation == FactionSettlementLocation.Orbit
        || draft.arrivalLocation == FactionArrivalLocation.Orbit || draft.arrivalLocation == FactionArrivalLocation.Both
        || draft.neutralArrivalLocation == FactionArrivalLocation.Orbit || draft.neutralArrivalLocation == FactionArrivalLocation.Both;

    private void ShowSettlementLocationMenu()
    {
        List<FloatMenuOption> options = new List<FloatMenuOption>();
        foreach (FactionSettlementLocation value in Enum.GetValues(typeof(FactionSettlementLocation)))
        {
            bool available = value != FactionSettlementLocation.Orbit || ModsConfig.OdysseyActive;
            options.Add(new FloatMenuOption(SettlementLocationLabel(value) + (available ? "" : " (requires Odyssey)"), available ? () =>
            {
                draft.settlementLocation = value;
                InvalidateValidation();
            } : (Action)null));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private void ShowArrivalLocationMenu() => ShowArrivalLocationMenu(false);
    private void ShowNeutralArrivalLocationMenu() => ShowArrivalLocationMenu(true);

    private void ShowArrivalLocationMenu(bool neutral)
    {
        List<FloatMenuOption> options = new List<FloatMenuOption>();
        foreach (FactionArrivalLocation value in Enum.GetValues(typeof(FactionArrivalLocation)))
        {
            bool available = value == FactionArrivalLocation.Template || value == FactionArrivalLocation.Ground || ModsConfig.OdysseyActive;
            options.Add(new FloatMenuOption(ArrivalLocationLabel(value) + (available ? "" : " (requires Odyssey)"), available ? () =>
            {
                if (neutral) draft.neutralArrivalLocation = value;
                else draft.arrivalLocation = value;
                InvalidateValidation();
            } : (Action)null));
        }
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private static string SettlementLocationLabel(FactionSettlementLocation location)
    {
        return location == FactionSettlementLocation.Template ? "Template default"
            : location == FactionSettlementLocation.Ground ? "Ground"
            : location == FactionSettlementLocation.Orbit ? "Orbit" : "Invalid location";
    }

    private static string ArrivalLocationLabel(FactionArrivalLocation location)
    {
        return location == FactionArrivalLocation.Template ? "Template default"
            : location == FactionArrivalLocation.Ground ? "Ground"
            : location == FactionArrivalLocation.Orbit ? "Orbit"
            : location == FactionArrivalLocation.Both ? "Ground and orbit" : "Invalid location";
    }
}

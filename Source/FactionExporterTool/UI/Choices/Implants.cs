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
    private void ShowHealthProfileMenu(FactionPawnRoleDraft role)
    {
        List<FloatMenuOption> options = Enum.GetValues(typeof(PawnRoleHealthProfile))
            .Cast<PawnRoleHealthProfile>()
            .Select(profile => new FloatMenuOption(HealthProfileLabel(profile), delegate
            {
                InvalidateValidation();
                role.healthProfile = profile;
            }))
            .ToList();
        Find.WindowStack.Add(new FloatMenu(options));
    }

    private void ShowAddAugmentThingMenu(List<string> target)
    {
        List<ThingDef> choices = DefDatabase<ThingDef>.AllDefsListForReading
            .Where(IsSelectableAugmentThing)
            .OrderBy(PlayerFacingDefLabel)
            .ToList();
        Find.WindowStack.Add(new PortraitPickerWindow<ThingDef>("Choose implant", choices,
            def => def, def => def.techHediffsTags ?? Enumerable.Empty<string>(),
            def => { target.Add(def.defName); InvalidateValidation(); }, closeAfterSelection: false));
    }

    private void ShowAddAugmentTagMenu(List<string> target, string title)
    {
        ShowTagChoiceMenu(title, target, SelectableAugmentTagChoices(), "No implant groups available");
    }
}

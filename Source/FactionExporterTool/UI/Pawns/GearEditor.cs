using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow
{
    private sealed partial class PawnKindEditorWindow
    {
        private const float GearRowHeight = 128f;
        private const string ApparelNote = "Selected apparel replaces random clothing. RimWorld may add survival gear.";
        private const string WeaponNote = "Each pawn receives one selected weapon. Material and quality apply to the whole pool.";

        private float WeaponsHeight(float width) => 34f
            + (role.exactWeapon ? 34f + 70f + Math.Max(1, PawnGearUtility.WeaponNames(role).Count()) * 58f : StringChoiceListHeight(role.weaponTags));

        private void DrawWeapons(float width, ref float y)
        {
            DrawBehaviorChoice(width, ref y, "Weapons", role.exactWeapon ? "Selected weapons" : "Weapon groups", () => ShowGearMode(false));
            if (role.exactWeapon)
            {
                DrawWeaponPool(width, ref y);
            }
            else owner.DrawStringChoiceListEditorAt(0f, width, ref y, "Weapon groups", role.weaponTags,
                () => owner.ShowAddWeaponTagMenu(role.weaponTags), TagDisplayLabel);
        }

        private float ApparelHeight(float width) => 34f + (role.exactApparel
            ? ApparelGroups().Sum(group => 46f + (group.Value.Count == 0 ? 30f : group.Value.Count * GearRowHeight))
            : StringChoiceListHeight(role.apparelTags));

        private List<KeyValuePair<string, List<PawnGearDraft>>> ApparelGroups()
        {
            var groups = ApparelSections.ToDictionary(section => section, section => new List<PawnGearDraft>());
            foreach (PawnGearDraft gear in role.apparel)
            {
                string section = ApparelSection(DefDatabase<ThingDef>.GetNamedSilentFail(gear.thingDefName));
                if (!groups.TryGetValue(section, out List<PawnGearDraft> items)) groups.Add(section, items = new List<PawnGearDraft>());
                items.Add(gear);
            }
            return groups.OrderBy(group => ApparelSectionOrder(group.Key)).ToList();
        }

        private void DrawApparel(float width, ref float y)
        {
            DrawBehaviorChoice(width, ref y, "Clothing", role.exactApparel ? "Selected apparel" : "Clothing groups", () => ShowGearMode(true));
            if (!role.exactApparel)
            {
                owner.DrawStringChoiceListEditorAt(0f, width, ref y, "Clothing groups", role.apparelTags,
                    () => owner.ShowAddApparelTagMenu(role.apparelTags), TagDisplayLabel);
                return;
            }
            foreach (KeyValuePair<string, List<PawnGearDraft>> group in ApparelGroups())
            {
                Widgets.Label(new Rect(0f, y, width - 130f, 28f), group.Key);
                if (group.Key != "Unavailable")
                {
                    Rect add = new Rect(width - 120f, y, 120f, 28f);
                    if (Widgets.ButtonText(add, "Add")) ShowApparelPicker(group.Key);
                    TooltipHandler.TipRegion(add, "Choose apparel: " + group.Key + ". " + ApparelNote);
                }
                y += 34f;
                if (group.Value.Count == 0)
                {
                    Color previousColor = GUI.color;
                    GUI.color = Color.gray;
                    Widgets.Label(new Rect(16f, y, width - 16f, 24f), "none");
                    GUI.color = previousColor;
                    y += 30f;
                }
                else foreach (PawnGearDraft gear in group.Value) DrawGearRow(width, ref y, gear, () => role.apparel.Remove(gear));
                y += 12f;
            }
        }

        private void DrawGearRow(float width, ref float y, PawnGearDraft gear, Action remove)
        {
            Rect row = new Rect(0f, y, width, GearRowHeight - 8f);
            Widgets.DrawMenuSection(row);
            ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(gear.thingDefName);
            if (def != null) Widgets.DefIcon(new Rect(6f, y + 6f, 56f, 56f), def, drawPlaceholder: true);
            string label = def?.LabelCap.ToString() ?? "Unavailable: " + gear.thingDefName;
            Widgets.Label(new Rect(70f, y + 6f, width - 162f, 24f), label.Truncate(width - 162f));
            string coverage = "Layers: " + string.Join(", ", def?.apparel?.layers.Select(layer => layer.LabelCap.ToString()) ?? Enumerable.Empty<string>());
            Rect coverageRect = new Rect(70f, y + 32f, width - 82f, 24f);
            Widgets.Label(coverageRect, coverage.Truncate(coverageRect.width));
            TooltipHandler.TipRegion(coverageRect, coverage);
            TooltipHandler.TipRegion(row, label + "\n" + gear.thingDefName);
            if (Widgets.ButtonText(new Rect(width - 82f, y + 6f, 76f, 28f), "Remove")) Changed(remove);
            float buttonWidth = (width - 82f) / 2f;
            bool previousEnabled = GUI.enabled;
            GUI.enabled = previousEnabled && def?.MadeFromStuff == true;
            string material = string.IsNullOrWhiteSpace(gear.stuffDefName) ? "Automatic"
                : DefDatabase<ThingDef>.GetNamedSilentFail(gear.stuffDefName)?.LabelCap.ToString() ?? gear.stuffDefName;
            if (Widgets.ButtonText(new Rect(70f, y + 64f, buttonWidth, 28f), "Material: " + material)) ShowMaterialPicker(gear, def);
            GUI.enabled = previousEnabled && def?.HasComp(typeof(CompQuality)) == true;
            if (Widgets.ButtonText(new Rect(76f + buttonWidth, y + 64f, buttonWidth, 28f), "Quality: " + (gear.quality?.GetLabel() ?? "Automatic"))) ShowQualityMenu(gear);
            GUI.enabled = previousEnabled;
            y += GearRowHeight;
        }

        private void Changed(Action action)
        {
            if (owner.draft != faction || !faction.roles.Contains(role)) return;
            action();
            owner.InvalidateValidation();
            gearDirty = true;
        }

        private void ShowGearMode(bool apparel)
        {
            Find.WindowStack.Add(new FloatMenu(new List<FloatMenuOption>
            {
                new FloatMenuOption(apparel ? "Clothing groups" : "Weapon groups", () => Changed(() => { if (apparel) role.exactApparel = false; else role.exactWeapon = false; })),
                new FloatMenuOption(apparel ? "Selected apparel" : "Selected weapons", () => Changed(() => { if (apparel) role.exactApparel = true; else role.exactWeapon = true; }))
            }));
        }

        private void ShowWeaponPicker() => Find.WindowStack.Add(new PortraitPickerWindow<ThingDef>("Choose weapons",
            DefDatabase<ThingDef>.AllDefsListForReading.Where(PawnGearUtility.IsWieldableWeapon),
            def => def, GearCategories, def => Changed(() => PawnGearUtility.ToggleWeapon(role, def.defName)),
            def => role.weapon.thingDefName == def.defName || role.alternateWeaponDefNames.Contains(def.defName), closeAfterSelection: false));

        private void ShowApparelPicker(string section) => Find.WindowStack.Add(new PortraitPickerWindow<ThingDef>(
            "Choose apparel: " + section,
            DefDatabase<ThingDef>.AllDefsListForReading.Where(def => def.IsApparel && def.generateCommonality > 0f && ApparelSection(def) == section),
            def => def, def => def.apparel.layers.OrderBy(layer => layer.drawOrder).Select(layer => layer.LabelCap.ToString()), def => Changed(() =>
            {
                role.exactApparel = true;
                PawnGearDraft existing = role.apparel.FirstOrDefault(gear => gear.thingDefName == def.defName);
                if (existing != null) role.apparel.Remove(existing);
                else
                {
                    PawnGearDraft gear = new PawnGearDraft { thingDefName = def.defName };
                    string problem = PawnGearUtility.ApparelProblems(gear, DefDatabase<PawnKindDef>.GetNamedSilentFail(role.sourcePawnKindDefName), role.apparel).FirstOrDefault();
                    if (problem != null)
                        Messages.Message(problem, MessageTypeDefOf.RejectInput, false);
                    else
                    {
                        role.apparel.Add(gear);
                    }
                }
            }), def => role.apparel.Any(gear => gear.thingDefName == def.defName), closeAfterSelection: false,
                groupCategories: true));

        private void ShowMaterialPicker(PawnGearDraft gear, ThingDef def, bool weaponPool = false)
        {
            List<FloatMenuOption> options = new List<FloatMenuOption>
            {
                new FloatMenuOption("Automatic", () => Changed(() => gear.stuffDefName = string.Empty)),
                new FloatMenuOption("Choose material…", () => Find.WindowStack.Add(new PortraitPickerWindow<ThingDef>("Choose material",
                    weaponPool ? PawnGearUtility.WeaponMaterials(role) : PawnGearUtility.MaterialsFor(def), stuff => stuff,
                    stuff => stuff.stuffProps.categories.Select(category => category.LabelCap.ToString()),
                    stuff => Changed(() => gear.stuffDefName = stuff.defName))))
            };
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private void ShowQualityMenu(PawnGearDraft gear)
        {
            List<FloatMenuOption> options = new List<FloatMenuOption> { new FloatMenuOption("Automatic", () => Changed(() => gear.quality = null)) };
            options.AddRange(Enum.GetValues(typeof(QualityCategory)).Cast<QualityCategory>()
                .Select(quality => new FloatMenuOption(quality.GetLabel(), () => Changed(() => gear.quality = quality))));
            Find.WindowStack.Add(new FloatMenu(options));
        }

        private static IEnumerable<string> GearCategories(ThingDef def) => def.IsApparel
            ? def.apparel.layers.Select(layer => layer.LabelCap.ToString())
            : new[] { def.IsRangedWeapon ? "Ranged weapons" : "Melee weapons" };
    }
}

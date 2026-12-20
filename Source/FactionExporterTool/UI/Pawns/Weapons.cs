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
        private void DrawWeaponPool(float width, ref float y)
        {
            Rect choose = new Rect(0f, y, 150f, 28f);
            if (Widgets.ButtonText(choose, "Add weapon")) ShowWeaponPicker();
            TooltipHandler.TipRegion(choose, WeaponNote);
            y += 34f;
            List<string> names = PawnGearUtility.WeaponNames(role).ToList();
            if (names.Count == 0)
            {
                Widgets.Label(new Rect(0f, y, width, 28f), "Unarmed");
                y += 58f;
                return;
            }
            foreach (string name in names)
            {
                ThingDef def = DefDatabase<ThingDef>.GetNamedSilentFail(name);
                Rect row = new Rect(0f, y, width, 52f);
                Widgets.DrawMenuSection(row);
                if (def != null) Widgets.DefIcon(new Rect(4f, y + 4f, 44f, 44f), def, drawPlaceholder: true);
                string label = def?.LabelCap.ToString() ?? "Unavailable: " + name;
                Widgets.Label(new Rect(56f, y + 12f, width - 144f, 28f), label.Truncate(width - 144f));
                TooltipHandler.TipRegion(row, label);
                if (Widgets.ButtonText(new Rect(width - 82f, y + 12f, 76f, 28f), "Remove"))
                    Changed(() => PawnGearUtility.ToggleWeapon(role, name));
                y += 58f;
            }
            float half = (width - 6f) / 2f;
            Widgets.Label(new Rect(0f, y, width, 26f), "Settings for all selected weapons");
            y += 30f;
            string material = string.IsNullOrWhiteSpace(role.weapon.stuffDefName) ? "Automatic"
                : DefDatabase<ThingDef>.GetNamedSilentFail(role.weapon.stuffDefName)?.LabelCap.ToString() ?? role.weapon.stuffDefName;
            if (Widgets.ButtonText(new Rect(0f, y, half, 28f), "Material: " + material)) ShowMaterialPicker(role.weapon, null, true);
            if (Widgets.ButtonText(new Rect(half + 6f, y, half, 28f), "Quality: " + (role.weapon.quality?.GetLabel() ?? "Automatic"))) ShowQualityMenu(role.weapon);
            y += 40f;
        }
    }
}

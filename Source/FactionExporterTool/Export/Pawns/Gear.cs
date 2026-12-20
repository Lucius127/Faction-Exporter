using System.Collections.Generic;
using System.Linq;
using System.Xml.Linq;
using Verse;

namespace FactionExporterTool;

public static partial class FactionExportXmlWriter
{
    private static string ExactWeaponTag(PawnKindExportInfo pawnKind) => pawnKind.GeneratedDefName + "_ExactWeapon";

    private static void ApplyExactGear(XElement element, PawnKindExportInfo pawnKind)
    {
        if (pawnKind.ExactWeapon)
        {
            element.Elements("weaponTags").Remove();
            element.Add(new XElement("weaponTags", new XAttribute("Inherit", "False"),
                pawnKind.WeaponDefNames.Count == 0 ? null : new XElement("li", ExactWeaponTag(pawnKind))));
            SetElementValue(element, "weaponMoney", pawnKind.WeaponDefNames.Count == 0 ? "0~0" : "999999999~999999999");
            element.Elements("weaponStuffOverride").Remove();
            element.Elements("weaponStyleDef").Remove();
            element.Add(string.IsNullOrWhiteSpace(pawnKind.Weapon.stuffDefName)
                ? new XElement("weaponStuffOverride", new XAttribute("IsNull", "True")) : new XElement("weaponStuffOverride", pawnKind.Weapon.stuffDefName));
            element.Add(new XElement("weaponStyleDef", new XAttribute("IsNull", "True")));
            element.Elements("forceWeaponQuality").Remove();
            element.Add(pawnKind.Weapon.quality.HasValue ? new XElement("forceWeaponQuality", pawnKind.Weapon.quality.Value)
                : new XElement("forceWeaponQuality", new XAttribute("IsNull", "True")));
            if (pawnKind.Weapon.quality.HasValue)
            {
                SetElementValue(element, "forceNormalGearQuality", "false");
            }
            if (pawnKind.WeaponDefNames.Count > 0)
            {
                AddRequiredWorkTag(element, "Violent");
                if (pawnKind.WeaponDefNames.Any(name => DefDatabase<ThingDef>.GetNamedSilentFail(name)?.IsRangedWeapon == true))
                    AddRequiredWorkTag(element, "Shooting");
            }
        }
        if (!pawnKind.ExactApparel) return;
        element.Elements("apparelTags").Remove();
        element.Add(new XElement("apparelTags", new XAttribute("Inherit", "False")));
        SetElementValue(element, "apparelMoney", "0~0");
        SetElementValue(element, "nakedChance", "0");
        SetElementValue(element, "apparelAllowHeadgearChance", "1");
        SetElementValue(element, "apparelIgnoreSeasons", "true");
        SetElementValue(element, "apparelIgnorePollution", "true");
        SetElementValue(element, "ignoreFactionApparelStuffRequirements", "true");
        element.Elements("apparelRequired").Remove();
        element.Add(new XElement("apparelRequired", new XAttribute("Inherit", "False"), pawnKind.Apparel.Select(gear => new XElement("li", gear.thingDefName))));
        element.Elements("specificApparelRequirements").Remove();
        element.Add(new XElement("specificApparelRequirements", new XAttribute("Inherit", "False"), pawnKind.Apparel.Select(gear => new XElement("li",
            new XElement("apparelDef", gear.thingDefName),
            string.IsNullOrWhiteSpace(gear.stuffDefName) ? null : new XElement("stuff", gear.stuffDefName),
            gear.quality.HasValue ? new XElement("quality", gear.quality.Value) : null))));
        if (pawnKind.Apparel.Any(gear => gear.quality.HasValue)) SetElementValue(element, "forceNormalGearQuality", "false");
    }

    private static XDocument BuildGearPatchDocument(IReadOnlyList<PawnKindExportInfo> pawnKinds)
    {
        List<XElement> operations = new List<XElement>();
        foreach (var group in pawnKinds.Where(info => info.ExactWeapon)
            .SelectMany(info => info.WeaponDefNames.Select(name => new { Name = name, Info = info }))
            .GroupBy(item => item.Name).OrderBy(group => group.Key))
        {
            string xpath = "Defs/ThingDef[defName=" + XPathStringLiteral(group.Key) + "]";
            operations.Add(new XElement("li", new XAttribute("Class", "PatchOperationConditional"), new XElement("xpath", xpath + "/weaponTags"),
                new XElement("nomatch", new XAttribute("Class", "PatchOperationAdd"), new XElement("xpath", xpath), new XElement("value", new XElement("weaponTags")))));
            operations.Add(new XElement("li", new XAttribute("Class", "PatchOperationAdd"), new XElement("xpath", xpath + "/weaponTags"),
                new XElement("value", group.Select(item => ExactWeaponTag(item.Info)).Distinct().Select(tag => new XElement("li", tag)))));
        }
        return operations.Count == 0 ? null : new XDocument(new XElement("Patch", new XElement("Operation",
            new XAttribute("Class", "PatchOperationSequence"), new XElement("operations", operations))));
    }
}

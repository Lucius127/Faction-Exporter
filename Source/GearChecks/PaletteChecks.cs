using System.Collections;
using System.Reflection;
using System.Xml;
using System.Xml.Linq;
using FactionExporterTool;
using RimWorld;
using UnityEngine;
using Verse;

internal static partial class Program
{
    private static void RunPaletteChecks()
    {
        Color blue = new Color(0.1f, 0.3f, 0.8f);
        Color red = new Color(0.8f, 0.1f, 0.2f);
        FactionExportDraft draft = new FactionExportDraft { templateKey = "Blank", outputDefName = "PaletteTest", apparelColor = blue };
        draft.alternateApparelColors.AddRange(new[] { red, Color.white });
        XElement saved = (XElement)Call(Store, "ToXml", draft);
        FactionExportDraft restored = (FactionExportDraft)Call(Store, "FromXml", saved);
        Check(restored.apparelColor == blue && restored.alternateApparelColors.SequenceEqual(new[] { red, Color.white }),
            "Palette swatches survive saving and loading in order");
        draft.useApparelColors = false;
        restored = (FactionExportDraft)Call(Store, "FromXml", Call(Store, "ToXml", draft));
        XElement untouched = XElement.Parse("<PawnKindDef><apparelColor>(0, 1, 0)</apparelColor></PawnKindDef>");
        XElement disabled = new XElement(untouched);
        Call(Writer, "ApplyApparelColor", disabled, restored);
        Check(!restored.useApparelColors && restored.alternateApparelColors.Count == 2 && XNode.DeepEquals(disabled, untouched),
            "Turning a palette off preserves its swatches and source apparel colors");
        XElement legacy = new XElement(saved);
        legacy.SetAttributeValue("version", "10");
        legacy.Element("alternateApparelColors").Remove();
        legacy.Element("useApparelColors").Remove();
        restored = (FactionExportDraft)Call(Store, "FromXml", legacy);
        Check(restored.useApparelColors && restored.apparelColor == blue && restored.alternateApparelColors.Count == 0,
            "Version 10 single-color drafts become one-swatch palettes");
        foreach (XAttribute component in legacy.Element("apparelColor").Element("li").Attributes()) component.Value = "1";
        restored = (FactionExportDraft)Call(Store, "FromXml", legacy);
        Check(!restored.useApparelColors && restored.apparelColor == Color.white,
            "Legacy white keeps its original natural-color behavior");

        draft.useApparelColors = true;
        FactionPawnRoleDraft role = Role();
        role.exactApparel = true;
        role.apparel.Add(new PawnGearDraft { thingDefName = "GearTest_Shirt", stuffDefName = "GearTest_Steel", quality = QualityCategory.Good });
        XElement exact = (XElement)Call(Writer, "BuildPawnKindDefElement", draft, ExportInfo(role), null);
        Check(exact.Element("apparelRequired").Elements("li").Single().Value == "GearTest_Shirt"
            && exact.Element("specificApparelRequirements").Elements("li").First().Element("stuff").Value == "GearTest_Steel"
            && exact.Element("specificApparelRequirements").Elements("li").First().Element("quality").Value == "Good",
            "Palette export retains exact apparel, material, and quality requirements");
        role.exactApparel = false;
        XElement grouped = (XElement)Call(Writer, "BuildPawnKindDefElement", draft, ExportInfo(role), null);
        Check(grouped.Descendants("colorGenerator").Single().Elements("options").Elements("li").Count() == 3,
            "Group-based clothing receives the same palette without expanding pawn types");
        XElement repeat = (XElement)Call(Writer, "BuildPawnKindDefElement", draft, ExportInfo(role), null);
        Check(XNode.DeepEquals(grouped, repeat), "Repeated palette export is deterministic");
        draft.alternateApparelColors.Add(blue);
        XElement deduplicated = new XElement("PawnKindDef");
        Call(Writer, "ApplyApparelColor", deduplicated, draft);
        Check(deduplicated.Descendants("only").Count() == 3, "Repeated palette swatches do not silently bias color selection");

        XmlDocument xml = new XmlDocument(); xml.LoadXml(deduplicated.ToString());
        PawnKindDef kind = DirectXmlToObject.ObjectFromXml<PawnKindDef>(xml.DocumentElement, false);
        SpecificApparelRequirement requirement = kind.specificApparelRequirements.Single();
        Check(requirement.RequiredTag == null && requirement.ApparelDef == null && requirement.Stuff == null && requirement.Quality == null,
            "The color rule adds no clothing, material, or quality requirements");
        ThingDef shirt = Item("PaletteTest_Shirt", apparel: true);
        ThingDef coat = Item("PaletteTest_Coat", apparel: true);
        shirt.comps.Add(new CompProperties { compClass = typeof(CompColorable) });
        coat.comps.Add(new CompProperties { compClass = typeof(CompColorable) });
        shirt.graphicData = new GraphicData { color = Color.white };
        coat.graphicData = new GraphicData { color = Color.white };
        StatDefOf.MarketValue = new StatDef { defName = "PaletteTest_MarketValue" };
        StatDefOf.Insulation_Cold = new StatDef { defName = "PaletteTest_InsulationCold" };
        StatDefOf.Insulation_Heat = new StatDef { defName = "PaletteTest_InsulationHeat" };
        ThingDefOf.Apparel_Parka = coat;
        ThingDefOf.Apparel_Tuque = shirt;
        ThingDefOf.Cloth = DefDatabase<ThingDef>.GetNamed("GearTest_Steel");
        Check(PawnApparelGenerator.ApparelRequirementHandlesThing(requirement, shirt)
            && PawnApparelGenerator.ApparelRequirementHandlesThing(requirement, coat),
            "Native palette rule covers separate garments including unlisted survival apparel");
        Type menu = Mod.GetType("FactionExporterTool.MenuSample");
        Apparel first = (Apparel)Call(menu, "MakeGear", new PawnGearDraft { thingDefName = shirt.defName }, QualityCategory.Normal);
        Apparel second = (Apparel)Call(menu, "MakeGear", new PawnGearDraft { thingDefName = coat.defName }, QualityCategory.Normal);
        Pawn pawn = new Pawn { kindDef = kind };
        HashSet<Color> selectedColors = new();
        bool mixedOutfit = false;
        Rand.PushState(87);
        try
        {
            for (int i = 0; i < 30; i++)
            {
                PawnApparelGenerator.PostProcessApparel(first, pawn);
                PawnApparelGenerator.PostProcessApparel(second, pawn);
                Color a = first.TryGetComp<CompColorable>().Color;
                Color b = second.TryGetComp<CompColorable>().Color;
                selectedColors.Add(a); selectedColors.Add(b);
                mixedOutfit |= a != b;
            }
        }
        finally { Rand.PopState(); }
        Check(mixedOutfit && selectedColors.SetEquals(new[] { blue, red, Color.white }),
            "Native apparel processing draws independent palette colors for two garments on the same pawn");

        Type editorType = Mod.GetType("FactionExporterTool.FactionExporterWindow").GetNestedType("PawnKindEditorWindow", BindingFlags.NonPublic);
        object editor = System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(editorType);
        pawn.apparel = new Pawn_ApparelTracker(pawn);
        pawn.apparel.WornApparel.Add(first);
        Set(editor, "faction", draft);
        Set(editor, "preview", pawn);
        Set(editor, "previewSeed", 1234);
        MethodInfo applyColors = editorType.GetMethod("ApplyPreviewApparelColor", BindingFlags.NonPublic | BindingFlags.Instance);
        applyColors.Invoke(editor, new object[] { kind });
        Color originalColor = first.TryGetComp<CompColorable>().Color;
        pawn.apparel.WornApparel.Insert(0, second);
        Rand.PushState(952);
        try
        {
            for (int i = 0; i < 20; i++) _ = Rand.Value;
            applyColors.Invoke(editor, new object[] { kind });
        }
        finally { Rand.PopState(); }
        Check(first.TryGetComp<CompColorable>().Color == originalColor,
            "Adding apparel and consuming weapon randomness do not recolor existing preview garments");
        HashSet<Color> sampleColors = new();
        for (int seed = 0; seed < 30; seed++)
        {
            Set(editor, "previewSeed", seed);
            applyColors.Invoke(editor, new object[] { kind });
            sampleColors.Add(first.TryGetComp<CompColorable>().Color);
        }
        Check(sampleColors.Count > 1, "New preview samples can choose different garment colors");

        draft.alternateApparelColors.Add(new Color(float.NaN, 0f, 0f));
        Type issue = Mod.GetType("FactionExporterTool.FactionValidationIssue");
        IList issues = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(issue));
        Call(Mod.GetType("FactionExporterTool.FactionDraftValidator"), "ValidateIdentity", issues, draft);
        Check(issues.Cast<object>().Any(value => (string)issue.GetProperty("Code").GetValue(value) == "apparel.palette.invalid"),
            "Malformed palette values are rejected before export");
    }
}

using System.Collections;
using System.Reflection;
using System.Xml.Linq;
using FactionExporterTool;
using RimWorld;
using Verse;

internal static partial class Program
{
    private static void RunDependencyChecks()
    {
        ModContentPack animals = Pack("dependencytest.animals");
        ModContentPack culture = Pack("dependencytest.culture");
        ModContentPack other = Pack("dependencytest.other");
        ModContentPack unrelated = Pack("dependencytest.unrelated");
        ModContentPack tool = Pack("lucius.factionexporter");
        ModContentPack[] packs = { animals, culture, other, unrelated, tool };
        LoadedModManager.RunningModsListForReading.AddRange(packs);
        try
        {
            Type dependencyType = Writer.GetNestedType("DependencyInfo", BindingFlags.NonPublic);
            Array empty = Array.CreateInstance(dependencyType, 0);
            string[] Ids(object values) => ((IEnumerable)values).Cast<object>()
                .Select(value => (string)dependencyType.GetProperty("PackageId").GetValue(value)).ToArray();
            object Require(XDocument document, object existing = null) => Call(Writer, "RequireContentProviders", existing ?? empty, new[] { document });
            PawnKindDef animal = new() { defName = "DependencyAnimal", modContentPack = animals };
            DefDatabase<PawnKindDef>.Add(animal);
            XenotypeDef xeno = new() { defName = "DependencyXenotype", modContentPack = other };
            DefDatabase<XenotypeDef>.Add(xeno);
            XElement animalEntry = (XElement)Call(Writer, "PawnKindWeightElement", new KeyValuePair<string, float>(animal.defName, 1f));
            XElement xenoEntry = (XElement)Call(Writer, "XenotypeChanceElement", new XenotypeChanceDraft(xeno.defName, 1f));
            XElement faction = new("FactionDef", new XElement("defName", "DependencyTest"),
                new XElement("pawnGroupMakers", new XElement("li", new XElement("kindDef", "Trader"), new XElement("carriers", animalEntry))),
                new XElement("xenotypeSet", new XElement("xenotypeChances", xenoEntry)));
            foreach (string field in new[] { "allowedCultures", "styles", "requiredMemes", "caravanTraderKinds" })
                faction.Add(new XElement(field, new XElement("li", new XAttribute("MayRequire", culture.PackageId), field + "Choice")));
            XDocument document = new(new XElement("Defs", faction));
            XDocument original = new(document);
            object dependencies = Require(document);
            Check(Ids(dependencies).OrderBy(value => value).SequenceEqual(new[] { animals.PackageId, culture.PackageId, other.PackageId }.OrderBy(value => value)),
                "Selected animals, xenotypes, cultures, memes, styles and trader presets become explicit dependencies");
            Check(!document.Descendants().Attributes("MayRequire").Any(), "Required selections no longer silently disappear through optional guards");
            Check(document.Descendants(animal.defName).Single().Value == "1" && document.Descendants(xeno.defName).Single().Value == "1",
                "Dependency promotion preserves animal weights and xenotype chances");
            FactionExportDraft draft = new() { outputDefName = "DependencyTest", label = "Dependency test" };
            XDocument about = (XDocument)Call(Writer, "BuildIndividualAboutDocument", draft, dependencies, Ids(dependencies));
            Check(about.Descendants("modDependencies").Elements("li").Count() == 3
                && about.Descendants("modDependencies").Descendants("packageId").Any(node => node.Value == animals.PackageId),
                "Local providers without download links remain required in About.xml");
            Check(!about.Descendants("downloadUrl").Any() && !about.Descendants("steamWorkshopUrl").Any(),
                "Missing download locations do not produce invented links");
            Check((bool)Call(Writer, "IsLocalOnlyDependency", ((IEnumerable)dependencies).Cast<object>().First()),
                "Local required providers still qualify for the existing missing-link warning");
            Check(!Ids(dependencies).Contains(unrelated.PackageId), "Unrelated enabled mods are not dependencies");
            Check(Ids(Require(new XDocument(original), dependencies)).Length == 3, "Repeated references do not duplicate requirements");

            XDocument shared = XDocument.Parse("<Defs><PawnKindDef><weaponTags><li MayRequireAnyOf='dependencytest.animals,dependencytest.other'>Shared</li></weaponTags></PawnKindDef></Defs>");
            Check(Ids(Require(shared)).Length == 2 && !shared.Descendants().Attributes("MayRequireAnyOf").Any(),
                "A chosen shared pool retains both contributing loaded providers as explicit requirements");
            XDocument absent = XDocument.Parse("<Defs><FactionDef><optional MayRequire='dependencytest.absent'><li MayRequire='dependencytest.culture'>Unused</li></optional><core MayRequire='ludeon.rimworld'>Core</core><tool MayRequire='lucius.factionexporter'>Tool</tool></FactionDef></Defs>");
            Check(Ids(Require(absent)).Length == 0 && absent.Descendants("optional").Single().Attribute("MayRequire") != null,
                "Inactive template branches add no dependencies, and Core and exporter are excluded");
            XDocument all = XDocument.Parse("<Defs><FactionDef><li MayRequire='dependencytest.animals,dependencytest.absent'>Inactive</li></FactionDef></Defs>");
            Check(Ids(Require(all)).Length == 0, "A partially satisfied all-of condition is not treated as active content");
            XDocument any = XDocument.Parse("<Defs><FactionDef><li MayRequireAnyOf='dependencytest.animals,dependencytest.absent'>Active</li></FactionDef></Defs>");
            Check(Ids(Require(any)).SequenceEqual(new[] { animals.PackageId }), "Absent alternatives are not newly required");
            XDocument removed = new(original);
            removed.Descendants("carriers").Remove();
            Check(!Ids(Require(removed)).Contains(animals.PackageId), "Re-exporting after removing a selection drops its unused provider");
            Check(Call(Writer, "BuildCultureFallbackPatchDocument", document) == null,
                "Explicit cultures no longer emit a patch that silently replaces missing choices");
        }
        finally
        {
            foreach (ModContentPack pack in packs) LoadedModManager.RunningModsListForReading.Remove(pack);
        }
    }
}

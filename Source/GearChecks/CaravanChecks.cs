using System.Collections;
using System.Reflection;
using System.Xml.Linq;
using FactionExporterTool;
using RimWorld;
using Verse;

internal static partial class Program
{
    private static void RunCaravanChecks()
    {
        PawnKindDef source = DefDatabase<PawnKindDef>.GetNamed("GearSource");
        source.trader = false;
        FactionPawnRoleDraft role = Role();
        role.pawnType = "Trader";
        object info = ExportInfo(role);
        XElement pawn = (XElement)Call(Writer, "BuildPawnKindDefElement", new FactionExportDraft { outputDefName = "CaravanTest" }, info, null);
        Check(pawn.Element("trader")?.Value == "true", "A Trader role exports as a trader even when its source pawn was not one");
        ThingDef carrierRace = Item("CaravanTest_CarrierRace");
        carrierRace.race = new RaceProperties { packAnimal = true };
        PawnKindDef carrier = new PawnKindDef { defName = "CaravanTest_Carrier", race = carrierRace };
        DefDatabase<PawnKindDef>.Add(carrier);
        BiomeDef allowed = new BiomeDef { defName = "CaravanTest_Allowed", label = "Allowed test biome" };
        BiomeDef blocked = new BiomeDef { defName = "CaravanTest_Blocked", label = "Blocked test biome" };
        typeof(BiomeDef).GetField("allowedPackAnimals", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(allowed, new List<ThingDef> { carrierRace });
        DefDatabase<BiomeDef>.Add(allowed);
        DefDatabase<BiomeDef>.Add(blocked);
        XElement group = XElement.Parse("<li><kindDef>Trader</kindDef><commonality>100</commonality><traders><GearTest_Guard>1</GearTest_Guard></traders><carriers><CaravanTest_Carrier>1</CaravanTest_Carrier></carriers></li>");
        List<string> codes = CaravanCodes(group, info);
        Check(codes.SequenceEqual(new[] { "trade.caravan.biomes_unavailable" }), "Valid traders with limited pack animals warn about uncovered biomes");
        typeof(BiomeDef).GetField("allowedPackAnimals", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(blocked, new List<ThingDef> { carrierRace });
        Check(CaravanCodes(group, info).Count == 0, "Caravans with traders and carrier coverage pass roster validation");
        Type window = typeof(FactionExporterWindow);
        Check((bool)Call(window, "IsPackAnimalPawnKind", carrier), "Carrier selector accepts an animal permitted in settlement biomes");
        Check(((IEnumerable<string>)Call(window, "CarrierBiomes", carrier)).Count() == 2,
            "Carrier selector exposes the animal's permitted biome categories");
        Check(((string)Call(window, "CarrierTooltip", carrier)).Contains("Allowed test biome"),
            "Carrier tooltip names the permitted destinations");
        FieldInfo allowedAnimals = typeof(BiomeDef).GetField("allowedPackAnimals", BindingFlags.Instance | BindingFlags.NonPublic);
        allowedAnimals.SetValue(allowed, new List<ThingDef>());
        allowedAnimals.SetValue(blocked, new List<ThingDef>());
        Check(!(bool)Call(window, "IsPackAnimalPawnKind", carrier), "Cargo animals with no caravan destinations are excluded from the selector");
        IList noDestinations = CaravanIssues(group, info);
        Type issueType = Mod.GetType("FactionExporterTool.FactionValidationIssue");
        Check(noDestinations.Cast<object>().Any(issue => (string)issueType.GetProperty("Code").GetValue(issue) == "trade.caravan.no_destinations"
            && issueType.GetProperty("Severity").GetValue(issue).ToString() == "Error"),
            "An existing carrier pool with no supported destinations blocks export instead of merely warning");
        Type resultType = Mod.GetType("FactionExporterTool.FactionValidationResult");
        object result = Activator.CreateInstance(resultType, new object[] { noDestinations });
        Check(!(bool)resultType.GetProperty("CanExport").GetValue(result), "No-destination errors disable the actual export gate");
        allowed.canBuildBase = false;
        allowedAnimals.SetValue(allowed, new List<ThingDef> { carrierRace });
        Check(!(bool)Call(window, "IsPackAnimalPawnKind", carrier) && CaravanCodes(group, info).Contains("trade.caravan.no_destinations"),
            "Coverage in an uninhabitable biome does not make a caravan usable");
        allowed.canBuildBase = true;
        allowed.implemented = false;
        Check(!(bool)Call(window, "IsPackAnimalPawnKind", carrier), "Unimplemented biomes do not qualify a carrier");
        allowed.implemented = true;
        allowedAnimals.SetValue(blocked, new List<ThingDef> { carrierRace });
        Check((bool)Call(window, "IsPackAnimalPawnKind", carrier) && CaravanCodes(group, info).Count == 0,
            "Restoring compatible carriers clears the destination error");
        group.Element("carriers").Elements().Single().Name = "RemovedCarrier";
        Check(CaravanCodes(group, info).Contains("trade.caravan.carriers_unavailable"), "Removed carrier definitions block export");
        group.Element("carriers").Elements().Single().Name = carrier.defName;
        Check(!(bool)Call(window, "IsPackAnimalPawnKind", new object[] { null }), "Missing pawn kinds are excluded from the selector");
        group.Element("traders").Elements().Single().Value = "0";
        Check(CaravanCodes(group, info).Contains("trade.caravan.traders_unavailable"), "Zero-weight trader pools block export");
        group.Element("traders").Elements().Single().Value = "1";
        group.Element("carriers").RemoveNodes();
        Check(CaravanCodes(group, info).Contains("trade.caravan.carriers_unavailable"), "Missing pack animals block export");
        group.Element("carriers").Add(new XElement(carrier.defName, "0"));
        Check(CaravanCodes(group, info).Contains("trade.caravan.carriers_unavailable"), "Zero-weight pack animals cannot pass caravan checks");
        group.Element("carriers").Elements().Single().Value = "1";
        group.Element("traders").RemoveNodes();
        group.Element("traders").Add(new XElement(source.defName, "1"));
        Check(CaravanCodes(group, info).Contains("trade.caravan.traders_unavailable"), "Non-trader source pawns cannot silently fill caravan trader slots");
        group.Element("traders").RemoveNodes();
        group.Element("traders").Add(new XElement("GearTest_Guard", "1"));
        group.Element("commonality").Value = "0";
        Check(CaravanCodes(group, info).Contains("trade.caravan.traders_unavailable"), "Disabled trader groups cannot satisfy caravan readiness");
        group.Element("commonality").Value = "100";
        carrierRace.race.packAnimal = false;
        Check(CaravanCodes(group, info).Contains("trade.caravan.carriers_unavailable"), "Non-pack-animal carriers block export");
        carrierRace.race.packAnimal = true;
        Check(CaravanCodes(null, info).Contains("trade.caravan.traders_unavailable"), "A missing exported Trader group is diagnosed");
    }

    private static List<string> CaravanCodes(XElement group, params object[] roles)
    {
        Type issueType = Mod.GetType("FactionExporterTool.FactionValidationIssue");
        return CaravanIssues(group, roles).Cast<object>().Select(issue => (string)issueType.GetProperty("Code").GetValue(issue)).ToList();
    }

    private static IList CaravanIssues(XElement group, params object[] roles)
    {
        Type issueType = Mod.GetType("FactionExporterTool.FactionValidationIssue");
        IList issues = (IList)Activator.CreateInstance(typeof(List<>).MakeGenericType(issueType));
        XDocument document = new XDocument(new XElement("Defs", new XElement("FactionDef", new XElement("pawnGroupMakers", group))));
        Call(Mod.GetType("FactionExporterTool.FactionDraftValidator"), "ValidateCaravanRoster", issues, document, Infos(roles));
        return issues;
    }
}

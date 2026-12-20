using System.Reflection;
using RimWorld;
using UnityEngine;
using Verse;

internal static partial class Program
{
    private static void RunFacialChecks()
    {
        string file = @"C:\Program Files (x86)\Steam\steamapps\workshop\content\294100\1635901197\1.6\Assemblies\FacialAnimation.dll";
        if (!File.Exists(file)) file = @"C:\Program Files (x86)\Steam\steamapps\common\RimWorld\Mods\[FA]facial animations\1.6\Assemblies\FacialAnimation.dll";
        if (!File.Exists(file))
        {
            Console.WriteLine("SKIP Facial Animation integration checks: missing " + file);
            return;
        }
        ResolveEventHandler resolver = (_, request) => new AssemblyName(request.Name).Name.StartsWith("UnityEngine") ? typeof(Vector3).Assembly : null;
        AppDomain.CurrentDomain.AssemblyResolve += resolver;
        PawnKindDef source = DefDatabase<PawnKindDef>.GetNamed("GearSource");
        var originalComps = source.race.comps.ToList();
        try
        {
            Assembly facial = Assembly.LoadFrom(file);
            Type shapeType = facial.GetType("FacialAnimation.EyeballShapeDef", true);
            Def shape = (Def)Activator.CreateInstance(shapeType);
            shape.defName = "normal";
            typeof(DefDatabase<>).MakeGenericType(shapeType).GetMethod("Add", new[] { shapeType }).Invoke(null, new object[] { shape });
            Type[] facialTypes = new[] { "DrawFaceGraphicsComp", "FacialAnimationControllerComp", "EyeballControllerComp" }
                .Select(name => facial.GetType("FacialAnimation." + name, true)).ToArray();
            var facialProps = facialTypes.Select(type => new CompProperties { compClass = type }).ToList();
            source.race.comps.AddRange(facialProps);
            source.race.comps.AddRange(new[] { new CompProperties { compClass = typeof(CompForbiddable) },
                new CompProperties { compClass = typeof(CompColorable) }, new CompProperties { compClass = typeof(CompQuality) } });
            var configured = source.race.comps.ToArray();
            Pawn ordinary = new Pawn { def = source.race, kindDef = source };
            ordinary.InitializeComps();
            object Comp(Pawn pawn, Type type) => typeof(ThingWithComps).GetMethod("GetComp").MakeGenericMethod(type).Invoke(pawn, null);
            Check(facialTypes.All(type => Comp(ordinary, type) != null), "Ordinary pawns retain the installed Facial Animation components");
            Pawn Sample(int seed, XenotypeDef xenotype = null)
            {
                Rand.PushState(seed);
                try { return (Pawn)Call(Mod.GetType("FactionExporterTool.MenuSample"), "Create", source, xenotype, seed); }
                finally { Rand.PopState(); }
            }
            Pawn sample = Sample(91);
            Check(sample.AllComps.Count == configured.Length - facialProps.Count && sample.AllComps.All(comp => comp.GetType().Assembly != facial),
                "Main-menu samples exclude Facial Animation's render and controller components");
            Check(sample.AllComps.Count >= 3 && facialTypes.All(type => Comp(sample, type) == null),
                "Cached native component lookups cannot return removed facial controllers");
            Check(sample.GetComp<CompColorable>() != null && sample.GetComp<CompQuality>() != null
                && sample.AllComps.All(comp => comp.parent == sample && comp.props != null),
                "Preview filtering preserves unrelated components and their ownership");
            Check(!(bool)Call(facial.GetType("FacialAnimation.FAHelper", true), "ShouldDrawPawn", sample),
                "Facial Animation leaves the preview's normal head rendering enabled");
            Check(source.race.comps.SequenceEqual(configured) && facialTypes.All(type => Comp(ordinary, type) != null),
                "Preview filtering does not edit race definitions or another pawn's components");
            Call(Mod.GetType("FactionExporterTool.MenuSample"), "Dress", sample, Role());
            Pawn recreated = Sample(92);
            Check(facialTypes.All(type => Comp(sample, type) == null && Comp(recreated, type) == null),
                "Redressing and recreating menu previews keep facial animation disabled");
            source.race.comps.Clear();
            source.race.comps.AddRange(facialProps);
            Pawn onlyFacial = Sample(93);
            Check(onlyFacial.AllComps.Count == 0 && onlyFacial.GetComp<ThingComp>() == null
                && facialTypes.All(type => Comp(onlyFacial, type) == null),
                "Removing a sample's last facial component leaves safe empty native lookups");
            source.race.comps.Clear();
            source.race.comps.Add(new CompProperties { compClass = typeof(CompColorable) });
            Pawn withoutFacial = Sample(94);
            Check(withoutFacial.AllComps.Count == 1 && withoutFacial.GetComp<CompColorable>() != null,
                "Preview creation also works on races with no facial-animation components");
            FieldInfo biotechActive = typeof(ModsConfig).GetField("biotechActive", BindingFlags.Static | BindingFlags.NonPublic);
            FieldInfo biotechInstalled = typeof(ModLister).GetField("biotechInstalled", BindingFlags.Static | BindingFlags.NonPublic);
            object oldActive = biotechActive.GetValue(null), oldInstalled = biotechInstalled.GetValue(null);
            try
            {
                biotechActive.SetValue(null, true);
                biotechInstalled.SetValue(null, true);
                source.race.comps.Clear();
                source.race.comps.AddRange(configured);
                var gene = new GeneDef { defName = "FacialPreviewGene" };
                var firstXeno = new XenotypeDef { defName = "FacialPreviewFirst", genes = new List<GeneDef> { gene } };
                var secondXeno = new XenotypeDef { defName = "FacialPreviewSecond", genes = new List<GeneDef> { gene } };
                Pawn firstSample = Sample(95, firstXeno), secondSample = Sample(96, secondXeno);
                Check(firstSample.genes.Xenotype == firstXeno && secondSample.genes.Xenotype == secondXeno
                    && facialTypes.All(type => Comp(firstSample, type) == null && Comp(secondSample, type) == null),
                    "Selecting different xenotypes preserves Facial Animation exclusion on menu samples");
            }
            finally
            {
                biotechActive.SetValue(null, oldActive);
                biotechInstalled.SetValue(null, oldInstalled);
            }
        }
        finally
        {
            source.race.comps.Clear();
            source.race.comps.AddRange(originalComps);
            AppDomain.CurrentDomain.AssemblyResolve -= resolver;
        }
    }
}

using System.Reflection;
using System.Xml.Linq;
using FactionExporterTool;
using HarmonyLib;
using RimWorld;
using Verse;

internal static partial class Program
{
    private static void RunSmokeChecks()
    {
        Check(Mod.GetTypes().Length > 0, "All exporter types load against the installed 1.7 assemblies");
        string[] references = Mod.GetReferencedAssemblies().Select(reference => reference.Name).ToArray();
        Check(references.Contains("UnityStubs") && !references.Any(name => name.StartsWith("UnityEngine.")),
            "The 1.7 assembly uses the current engine bridge");
        Array dependencies = Array.CreateInstance(Writer.GetNestedType("DependencyInfo", BindingFlags.NonPublic), 0);
        var about = (XDocument)Call(Writer, "BuildAboutDocument", dependencies, Array.Empty<string>());
        Check(about.Root.Element("supportedVersions").Elements("li").Select(item => item.Value)
            .SequenceEqual(new[] { VersionControl.CurrentVersion.ToString(2) }),
            "Shared export metadata declares only the running game's major/minor version");
        _ = new FactionExporterToolMod(null);
        MethodInfo target = typeof(DebugWindowsOpener).GetMethod("DrawButtons", BindingFlags.Instance | BindingFlags.NonPublic);
        Check(Harmony.GetPatchInfo(target).Postfixes.Any(patch => patch.owner == "lucius.factionexporter"),
            "The real mod constructor installs the 1.7 debug toolbar Harmony patch");
        string root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
        XDocument loadFolders = XDocument.Load(Path.Combine(root, "LoadFolders.xml"));
        foreach (string version in new[] { "1.6", "1.7" })
        {
            var folders = loadFolders.Root.Element("v" + version).Elements("li").Reverse()
                .Select(item => item.Value == "/" ? root : Path.Combine(root, item.Value)).ToList();
            var assemblies = ModContentPack.GetAllFilesForModPreserveOrder(null, "Assemblies", null, folders);
            var textures = ModContentPack.GetAllFilesForModPreserveOrder(null, "Textures", null, folders);
            Check(assemblies.Count == 1 && assemblies[0].Item2.FullName.StartsWith(Path.Combine(root, version))
                && textures.Count == 1 && textures[0].Item2.FullName.StartsWith(Path.Combine(root, "Common")),
                "Vanilla loader selects only the " + version + " DLL and the shared icon");
        }
    }
}

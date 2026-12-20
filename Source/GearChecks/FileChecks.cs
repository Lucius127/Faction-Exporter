using System.Diagnostics;
using System.Reflection;
using System.Xml.Linq;

internal static partial class Program
{
    private static void RunExportFileChecks()
    {
        string mods = Path.Combine(AppContext.BaseDirectory, "Mods");
        string root = Path.Combine(mods, "LinkedExportFixture");
        string outside = Path.Combine(AppContext.BaseDirectory, "LinkTargetFixture");
        string linked = Path.Combine(root, "Linked");
        Directory.CreateDirectory(root);
        Directory.CreateDirectory(outside);
        string original = Path.Combine(root, "original.txt");
        string sentinel = Path.Combine(outside, "preserve.txt");
        File.WriteAllText(original, "original export");
        File.WriteAllText(sentinel, "external content");
        XDocument about = XDocument.Parse("<ModMetaData><packageId>export.linkfixture</packageId></ModMetaData>");
        XDocument manifest = XDocument.Parse("<FactionExporterToolDependencyManifest schemaVersion='1' factionDefName='LinkFixture' packageId='export.linkfixture'><exports><li><defName>LinkFixture</defName></li></exports></FactionExporterToolDependencyManifest>");
        Directory.CreateDirectory(Path.Combine(root, "About"));
        about.Save(Path.Combine(root, "About", "About.xml"));
        manifest.Save(Path.Combine(root, "About", "FactionExporterTool.Dependencies.xml"));
        void Save()
        {
            Call(Writer, "SaveExportPackage", mods, root, "LinkFixture", about, manifest,
                XDocument.Parse("<Defs />"), XDocument.Parse("<Defs />"), null);
        }
        bool Rejected(Action action)
        {
            try { action(); }
            catch (Exception ex) when (ex is InvalidOperationException || ex is TargetInvocationException { InnerException: InvalidOperationException })
            {
                Exception error = ex is TargetInvocationException ? ex.InnerException : ex;
                return error.Message.Contains("linked file or directory") && error.Message.Contains(linked);
            }
            return false;
        }
        try
        {
            foreach (string target in new[] { outside, root })
            {
                CreateFixtureJunction(linked, target);
                try
                {
                    Check(Rejected(Save), "Export rejects " + (target == root ? "a directory cycle" : "an external directory link") + " with its path");
                    Check(File.ReadAllText(original) == "original export" && File.ReadAllText(sentinel) == "external content",
                        "Rejected linked export preserves both original and external files");
                    Check(Rejected(() => ((IEnumerable<string>)Call(Writer, "ExportXmlFiles", root)).ToList()),
                        "Definition scanning rejects linked directories before traversing them");
                    Check(Rejected(() => Call(Writer, "ValidateExportTree", linked)),
                        "Export validation rejects a linked package root");
                    Check(Rejected(() => Call(Writer, "ValidateIndividualExport", mods, linked, "LinkFixture", "export.linkfixture")),
                        "Destination ownership validation rejects a linked package root");
                }
                finally { Directory.Delete(linked); }
            }
            bool fileLinkCreated = false;
            try
            {
                File.CreateSymbolicLink(linked, sentinel);
                fileLinkCreated = true;
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException || ex is IOException && (ex.HResult & 0xffff) == 1314)
            {
                Console.WriteLine("SKIP file symlink check: Windows symlink creation permission is unavailable; directory junction checks ran.");
            }
            if (fileLinkCreated)
            {
                try
                {
                    Check(Rejected(Save) && File.ReadAllText(sentinel) == "external content",
                        "Export rejects linked files without reading external content into the package");
                }
                finally { File.Delete(linked); }
            }
            Save();
            Check(File.ReadAllText(original) == "original export" && File.Exists(Path.Combine(root, "About", "About.xml")),
                "An ordinary package still updates successfully after link rejection");
            CheckDirectExportFiles(mods, root, about, manifest);
        }
        finally
        {
            if (Directory.Exists(linked)) Directory.Delete(linked);
            if (File.Exists(linked)) File.Delete(linked);
            Directory.Delete(root, true);
            File.Delete(sentinel);
            Directory.Delete(outside);
        }
    }

    private static void CheckDirectExportFiles(string mods, string root, XDocument about, XDocument manifest)
    {
        var before = Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories)
            .ToDictionary(path => path, File.ReadAllText);
        bool Unchanged() => before.All(item => File.ReadAllText(item.Key) == item.Value);
        void Save(XDocument metadata) => Call(Writer, "SaveExportPackage", mods, root, "LinkFixture", metadata, manifest,
            XDocument.Parse("<Defs><FactionDef><defName>Changed</defName></FactionDef></Defs>"), XDocument.Parse("<Defs />"), null);
        bool Fails(Action action, Type errorType)
        {
            try { action(); }
            catch (TargetInvocationException ex) when (errorType.IsInstanceOfType(ex.InnerException)) { return true; }
            return false;
        }
        XDocument invalid = new XDocument(about);
        invalid.Root.Add(new XElement("description", "Invalid\0text"));
        Check(Fails(() => Save(invalid), typeof(ArgumentException)) && Unchanged(),
            "All export XML is serialized in memory before any existing file is changed");
        string aboutPath = Path.Combine(root, "About", "About.xml");
        FileAttributes attributes = File.GetAttributes(aboutPath);
        try
        {
            File.SetAttributes(aboutPath, attributes | FileAttributes.ReadOnly);
            Check(Fails(() => Save(about), typeof(InvalidOperationException)) && Unchanged(),
                "A read-only output file is diagnosed before changing other export files");
        }
        finally { File.SetAttributes(aboutPath, attributes); }
        string blocked = Path.Combine(root, "Patches", "LinkFixture_Gear.xml");
        Directory.CreateDirectory(blocked);
        try
        {
            Check(Fails(() => Save(about), typeof(InvalidOperationException)) && Unchanged(),
                "A directory occupying an output filename blocks export without changing existing files");
        }
        finally
        {
            Directory.Delete(blocked);
            Directory.Delete(Path.GetDirectoryName(blocked));
        }
        string outside = Path.Combine(AppContext.BaseDirectory, "EscapedExportFixture");
        Check(Fails(() => Call(Writer, "SaveExportPackage", mods, outside, "LinkFixture", about, manifest,
            XDocument.Parse("<Defs />"), XDocument.Parse("<Defs />"), null), typeof(InvalidOperationException))
            && !Directory.Exists(outside), "An export destination outside Mods is rejected before writing");
        string originalAbout = File.ReadAllText(aboutPath);
        try
        {
            XDocument.Parse("<ModMetaData><packageId>unrelated.fixture</packageId></ModMetaData>").Save(aboutPath);
            Check(Fails(() => Save(about), typeof(InvalidOperationException))
                && File.ReadAllText(Path.Combine(root, "original.txt")) == before[Path.Combine(root, "original.txt")],
                "An unrelated mod cannot be overwritten by the package writer");
        }
        finally { File.WriteAllText(aboutPath, originalAbout); }
        var siblings = Directory.EnumerateFileSystemEntries(AppContext.BaseDirectory).ToHashSet(StringComparer.OrdinalIgnoreCase);
        Save(about);
        Check(siblings.SetEquals(Directory.EnumerateFileSystemEntries(AppContext.BaseDirectory))
            && Directory.EnumerateFiles(root, "*", SearchOption.AllDirectories).Count() == before.Count,
            "Updating writes only export files and leaves no disk backups or temporary files");
        string drafts = (string)Call(Store, "DraftsRoot", false);
        Check(drafts == Path.Combine(Verse.GenFilePaths.SaveDataFolderPath, "FactionExporterTool", "Drafts"),
            "Saved drafts use the game's user data folder");
    }

    private static void CreateFixtureJunction(string link, string target)
    {
        string fixtureRoot = Path.GetFullPath(AppContext.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
        if (!Path.GetFullPath(link).StartsWith(fixtureRoot, StringComparison.OrdinalIgnoreCase)
            || !Path.GetFullPath(target).StartsWith(fixtureRoot, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Junction fixtures must stay in the test output directory.");
        var start = new ProcessStartInfo("powershell.exe") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true };
        start.ArgumentList.Add("-NoProfile");
        start.ArgumentList.Add("-NonInteractive");
        start.ArgumentList.Add("-Command");
        start.ArgumentList.Add("New-Item -ItemType Junction -Path '" + link.Replace("'", "''")
            + "' -Target '" + target.Replace("'", "''") + "' -ErrorAction Stop | Out-Null");
        using Process process = Process.Start(start);
        string error = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0) throw new InvalidOperationException("Cannot create junction fixture: " + error);
    }
}

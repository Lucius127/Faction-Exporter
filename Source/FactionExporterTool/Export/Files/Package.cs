using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using Verse;

namespace FactionExporterTool;

public static partial class FactionExportXmlWriter
{
    private static T ReadPackageScan<T>(string packageRoot, Func<T> read)
    {
        try
        {
            return read();
        }
        catch (Exception ex) when (ex is XmlException || ex is IOException || ex is UnauthorizedAccessException)
        {
            Log.Warning("[FactionExporterTool] Could not inspect mod files at " + packageRoot
                + "; this scan was skipped and the files were left unchanged: " + ex.Message);
            return default;
        }
    }

    private static string ExportPackageIdAt(string packageRoot)
    {
        string aboutPath = Path.Combine(packageRoot, "About", "About.xml");
        return File.Exists(aboutPath)
            ? XDocument.Load(aboutPath).Root?.Element("packageId")?.Value?.Trim()
            : null;
    }

    private static void SaveExportPackage(
        string modsRoot,
        string modRoot,
        string outputDefName,
        XDocument aboutDocument,
        XDocument dependencyManifestDocument,
        XDocument factionDefDocument,
        XDocument pawnKindDefsDocument,
        XDocument gearPatchDocument)
    {
        string fullRoot = Path.GetFullPath(modRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string fullMods = Path.GetFullPath(modsRoot).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        if (!string.Equals(Directory.GetParent(fullRoot)?.FullName, fullMods, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Export folder must be directly inside the Mods folder: " + modRoot + ".");
        IndividualModRoot(modsRoot, outputDefName);
        for (DirectoryInfo directory = new DirectoryInfo(fullRoot); directory != null; directory = directory.Parent)
            if (directory.Exists) RejectLinkedExportPath(directory.FullName);
        if (File.Exists(fullRoot))
            throw new InvalidOperationException("Export folder is occupied by a file: " + fullRoot + ".");
        if (Directory.Exists(fullRoot))
        {
            ValidateExportTree(fullRoot);
            bool combined = aboutDocument.Root?.Element("packageId")?.Value == ExportModPackageId;
            if (combined ? ExportPackageIdAt(fullRoot) != ExportModPackageId : !IsIndividualExportPackage(fullRoot, outputDefName))
                throw new InvalidOperationException("This folder does not belong to this export and cannot be replaced: " + fullRoot + ".");
        }

        var documents = new Dictionary<string, XDocument>
        {
            [Path.Combine(fullRoot, "Defs", "FactionDefs", outputDefName + ".xml")] = factionDefDocument,
            [Path.Combine(fullRoot, "Defs", "PawnKindDefs", outputDefName + "_PawnKinds.xml")] = pawnKindDefsDocument,
            [Path.Combine(fullRoot, "Patches", outputDefName + "_Gear.xml")] = gearPatchDocument,
            [Path.Combine(fullRoot, "Patches", outputDefName + "_CultureFallback.xml")] = BuildCultureFallbackPatchDocument(factionDefDocument),
            [Path.Combine(fullRoot, "About", DependencyManifestFileName)] = dependencyManifestDocument,
            [Path.Combine(fullRoot, "About", "About.xml")] = aboutDocument
        };
        var content = new Dictionary<string, byte[]>();
        foreach (KeyValuePair<string, XDocument> item in documents)
        {
            if (Directory.Exists(item.Key))
                throw new InvalidOperationException("Export file path is occupied by a folder: " + item.Key + ".");
            if (File.Exists(item.Key) && (File.GetAttributes(item.Key) & FileAttributes.ReadOnly) != 0)
                throw new InvalidOperationException("Export file is read-only: " + item.Key + ".");
            for (DirectoryInfo parent = Directory.GetParent(item.Key); parent != null
                && !string.Equals(parent.FullName, fullRoot, StringComparison.OrdinalIgnoreCase); parent = parent.Parent)
                if (File.Exists(parent.FullName))
                    throw new InvalidOperationException("Export folder path is occupied by a file: " + parent.FullName + ".");
            if (item.Value == null)
            {
                content.Add(item.Key, null);
                continue;
            }
            using var stream = new MemoryStream();
            using (XmlWriter writer = XmlWriter.Create(stream, new XmlWriterSettings { Indent = true, OmitXmlDeclaration = false }))
                item.Value.Save(writer);
            content.Add(item.Key, stream.ToArray());
        }

        foreach (KeyValuePair<string, byte[]> item in content)
        {
            if (item.Value == null)
            {
                if (File.Exists(item.Key)) File.Delete(item.Key);
                continue;
            }
            Directory.CreateDirectory(Path.GetDirectoryName(item.Key));
            File.WriteAllBytes(item.Key, item.Value);
        }
    }

    private static void ValidateExportTree(string root)
    {
        RejectLinkedExportPath(root);
        foreach (string entry in Directory.EnumerateFileSystemEntries(root))
        {
            RejectLinkedExportPath(entry);
            if (Directory.Exists(entry)) ValidateExportTree(entry);
        }
    }

    private static void RejectLinkedExportPath(string path)
    {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new InvalidOperationException("Export cannot follow a linked file or directory: " + path + ".");
    }

    private static IEnumerable<string> ExportXmlFiles(string root)
    {
        RejectLinkedExportPath(root);
        foreach (string file in Directory.EnumerateFiles(root, "*.xml", SearchOption.TopDirectoryOnly))
        {
            RejectLinkedExportPath(file);
            yield return file;
        }
        foreach (string directory in Directory.EnumerateDirectories(root, "*", SearchOption.TopDirectoryOnly))
            foreach (string file in ExportXmlFiles(directory))
                yield return file;
    }
}

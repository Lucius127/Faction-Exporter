using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

internal static partial class FactionDraftFileStore
{
    private static string SafeFileName(string value)
    {
        string cleaned = string.IsNullOrWhiteSpace(value) ? "FactionDraft" : value.Trim();
        foreach (char invalid in System.IO.Path.GetInvalidFileNameChars())
        {
            cleaned = cleaned.Replace(invalid, '_');
        }

        return string.IsNullOrWhiteSpace(cleaned) ? "FactionDraft" : cleaned;
    }

    private static int DraftVersion(XElement root)
    {
        string rawVersion = root?.Attribute("version")?.Value?.Trim();
        int version;
        if (string.IsNullOrWhiteSpace(rawVersion))
        {
            version = OldestSupportedDraftVersion;
        }
        else if (!int.TryParse(rawVersion, NumberStyles.Integer, CultureInfo.InvariantCulture, out version))
        {
            throw new InvalidOperationException("draft file version is invalid: " + rawVersion);
        }

        if (version < OldestSupportedDraftVersion || version > CurrentDraftVersion)
        {
            throw new InvalidOperationException(
                "draft version " + version + " is unsupported; update Faction exporter tool");
        }

        return version;
    }

    private static string DraftId(XElement root, int version)
    {
        string rawId = Text(root, "draftId").Trim();
        if (Guid.TryParseExact(rawId, "N", out Guid parsed))
        {
            return parsed.ToString("N");
        }
        if (version >= 5)
        {
            throw new InvalidOperationException("draft ID is missing or invalid");
        }

        return Guid.NewGuid().ToString("N");
    }

    private static string ExistingDraftPathInRoot(string path, string root)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        string fullRoot = System.IO.Path.GetFullPath(root).TrimEnd(
            System.IO.Path.DirectorySeparatorChar,
            System.IO.Path.AltDirectorySeparatorChar);
        string fullPath = System.IO.Path.GetFullPath(path);
        string parent = System.IO.Path.GetDirectoryName(fullPath)?.TrimEnd(
            System.IO.Path.DirectorySeparatorChar,
            System.IO.Path.AltDirectorySeparatorChar);
        return string.Equals(parent, fullRoot, StringComparison.OrdinalIgnoreCase)
            ? fullPath
            : null;
    }

    private static string NewDraftPath(FactionExportDraft draft, string root)
    {
        string baseName = SafeFileName(string.IsNullOrWhiteSpace(draft.outputDefName) ? draft.label : draft.outputDefName);
        string path;
        do
        {
            Guid parsed;
            if (!Guid.TryParseExact(draft.draftId, "N", out parsed))
            {
                parsed = Guid.NewGuid();
            }
            draft.draftId = parsed.ToString("N");
            path = System.IO.Path.Combine(root, baseName + "." + draft.draftId + ".xml");
            if (File.Exists(path))
            {
                draft.draftId = Guid.NewGuid().ToString("N");
            }
        }
        while (File.Exists(path));

        return path;
    }

    private static void SaveDocument(XDocument document, string path)
    {
        string temporaryPath = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        XmlWriterSettings settings = new XmlWriterSettings
        {
            Indent = true,
            OmitXmlDeclaration = false
        };

        try
        {
            using (XmlWriter writer = XmlWriter.Create(temporaryPath, settings))
            {
                document.Save(writer);
            }

            if (File.Exists(path))
            {
                File.Replace(temporaryPath, path, null);
            }
            else
            {
                File.Move(temporaryPath, path);
            }
        }
        finally
        {
            if (File.Exists(temporaryPath))
            {
                File.Delete(temporaryPath);
            }
        }
    }
}

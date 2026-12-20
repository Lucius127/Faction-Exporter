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

public static partial class FactionExportXmlWriter
{
    private sealed class ModDefXmlIndex
    {
        private readonly List<string> files;
        private readonly Dictionary<string, Dictionary<string, XElement>> matches = new Dictionary<string, Dictionary<string, XElement>>(StringComparer.Ordinal);
        private readonly Dictionary<string, HashSet<string>> misses = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        private readonly HashSet<string> indexedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        public ModDefXmlIndex(IEnumerable<string> files)
        {
            this.files = files?.ToList() ?? new List<string>();
        }

        public XElement Get(string elementName, string defName, string context)
        {
            if (matches.TryGetValue(elementName, out Dictionary<string, XElement> defs)
                && defs.TryGetValue(defName, out XElement match))
            {
                return match;
            }
            if (misses.TryGetValue(elementName, out HashSet<string> missingDefs)
                && missingDefs.Contains(defName))
            {
                return null;
            }

            foreach (string file in files)
            {
                IndexFile(file, context);
                if (!matches.TryGetValue(elementName, out defs)
                    || !defs.TryGetValue(defName, out match))
                {
                    continue;
                }
                return match;
            }

            if (missingDefs == null)
            {
                missingDefs = new HashSet<string>(StringComparer.Ordinal);
                misses.Add(elementName, missingDefs);
            }
            missingDefs.Add(defName);
            return null;
        }

        private void IndexFile(string file, string context)
        {
            if (!indexedFiles.Add(file))
            {
                return;
            }

            foreach (XElement element in LoadElements(file, context))
            {
                string elementName = element.Name.LocalName;
                string defName = element.Element("defName")?.Value?.Trim();
                if (string.IsNullOrWhiteSpace(elementName) || string.IsNullOrWhiteSpace(defName))
                {
                    continue;
                }

                if (!matches.TryGetValue(elementName, out Dictionary<string, XElement> defs))
                {
                    defs = new Dictionary<string, XElement>(StringComparer.Ordinal);
                    matches.Add(elementName, defs);
                }
                if (!defs.ContainsKey(defName))
                {
                    defs.Add(defName, element);
                }
            }
        }

        private static List<XElement> LoadElements(string file, string context)
        {
            try
            {
                XDocument document = XDocument.Load(file);
                return document.Root?.Elements().Select(element => new XElement(element)).ToList()
                    ?? new List<XElement>();
            }
            catch (Exception ex)
            {
                Log.Warning("[FactionExporterTool] Could not read XML while " + context + ": " + file + " - " + ex.Message);
                return new List<XElement>();
            }
        }
    }
}

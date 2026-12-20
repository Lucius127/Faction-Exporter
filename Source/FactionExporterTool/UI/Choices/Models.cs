using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using RimWorld;
using UnityEngine;
using Verse;

#pragma warning disable 0618

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow : Window
{
    private sealed class BackstoryCategoryChoice
    {
        private readonly List<string> sources = new List<string>();

        public BackstoryCategoryChoice(string category, string label)
        {
            Category = category ?? string.Empty;
            Label = label ?? Category;
        }

        public string Category { get; }
        public string Label { get; }
        public string SortLabel => Label;

        public bool IsShared => sources.Count != 1;

        public string SourceCategoryKey => sources.Count == 1 ? sources[0] : "shared";

        public string SourceCategoryLabel => sources.Count == 1 ? sources[0] : "Shared pools";

        public string DisplayLabel
        {
            get
            {
                if (sources.Count == 0)
                {
                    return Label;
                }

                string sourceText = string.Join(", ", sources.Take(3));
                if (sources.Count > 3)
                {
                    sourceText += " +" + (sources.Count - 3);
                }

                return Label + " - " + sourceText;
            }
        }

        public string SourceSummary
        {
            get
            {
                if (sources.Count == 0)
                {
                    return "Unknown source";
                }

                string sourceText = string.Join(", ", sources.Take(3));
                if (sources.Count > 3)
                {
                    sourceText += " +" + (sources.Count - 3);
                }

                return sourceText;
            }
        }

        public void AddSource(string source)
        {
            string cleaned = string.IsNullOrWhiteSpace(source) ? "Unknown source" : source;
            if (!sources.Contains(cleaned))
            {
                sources.Add(cleaned);
                sources.Sort(StringComparer.OrdinalIgnoreCase);
            }
        }
    }

    private sealed class IconChoice
    {
        public IconChoice(string path, string label, string source)
        {
            Path = path;
            string displayLabel = string.IsNullOrWhiteSpace(label) ? path : label;
            Tooltip = string.IsNullOrWhiteSpace(source)
                ? displayLabel + "\n" + path
                : displayLabel + "\n" + path + "\n" + source;
        }

        public string Path { get; }
        public string Tooltip { get; }
    }

    private sealed class TagChoice
    {
        private readonly List<string> sources = new List<string>();

        public TagChoice(string tag)
        {
            Tag = tag ?? string.Empty;
        }

        public string Tag { get; }

        public bool IsShared => sources.Count != 1;

        public string SourceCategoryKey => sources.Count == 1 ? sources[0] : "shared";

        public string SourceCategoryLabel => sources.Count == 1 ? sources[0] : "Shared tags";

        public string DisplayLabel
        {
            get
            {
                if (sources.Count == 0)
                {
                    return Tag;
                }

                return Tag + " - " + SourceSummary;
            }
        }

        public string SearchText => Tag + " " + string.Join(" ", sources);

        public string SourceSummary
        {
            get
            {
                if (sources.Count == 0)
                {
                    return "Unknown source";
                }

                string sourceText = string.Join(", ", sources.Take(3));
                if (sources.Count > 3)
                {
                    sourceText += " +" + (sources.Count - 3);
                }

                return sourceText;
            }
        }

        public void AddSource(string source)
        {
            string cleaned = string.IsNullOrWhiteSpace(source) ? "Unknown source" : source;
            if (!sources.Contains(cleaned))
            {
                sources.Add(cleaned);
                sources.Sort(StringComparer.OrdinalIgnoreCase);
            }
        }
    }
}

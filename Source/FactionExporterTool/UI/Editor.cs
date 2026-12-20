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
    private enum DraftSection
    {
        Presets,
        Identity,
        Icon,
        Xenotypes,
        Culture,
        Behavior,
        PawnKinds,
        Traders,
        Export
    }

    private enum PawnKindPickerRole
    {
        Basic,
        Options,
        Traders,
        Carriers,
        Guards,
        AnimalGuards
    }

    private const float WindowWidth = 1040f;

    private const float WindowHeight = 680f;

    private const float HeaderHeight = 34f;

    private const float Gap = 10f;

    private const float LeftWidth = 300f;

    private const float IconSize = 64f;

    private const float IconPadding = 10f;

    private const string BlankTemplateDefName = "FactionExporter_BlankTemplate";

    private static readonly FactionDef BlankFactionTemplate = new FactionDef
    {
        defName = BlankTemplateDefName,
        label = "Blank",
        description = "Start with an empty faction.",
        techLevel = TechLevel.Undefined,
        humanlikeFaction = false,
        startingCountAtWorldCreation = 0,
        maxConfigurableAtWorldCreation = 0
    };

    private static readonly List<BackstoryCategoryChoice> FallbackBackstoryCategoryChoices = new List<BackstoryCategoryChoice>
    {
        new BackstoryCategoryChoice("Outlander", "Outlander"),
        new BackstoryCategoryChoice("Offworld", "Offworld"),
        new BackstoryCategoryChoice("Tribal", "Tribal"),
        new BackstoryCategoryChoice("Pirate", "Pirate"),
        new BackstoryCategoryChoice("ImperialCommon", "Imperial common"),
        new BackstoryCategoryChoice("ImperialFighter", "Imperial fighters"),
        new BackstoryCategoryChoice("ImperialRoyal", "Imperial noble")
    };

    private static readonly Dictionary<string, Texture2D> FactionIconTextureCache = new Dictionary<string, Texture2D>();

    private static List<TagChoice> cachedWeaponTagChoices;

    private static List<TagChoice> cachedApparelTagChoices;

    private static List<TagChoice> cachedAugmentTagChoices;

    private static int cachedWeaponTagThingDefCount = -1;

    private static int cachedWeaponTagPawnKindDefCount = -1;

    private static int cachedApparelTagThingDefCount = -1;

    private static int cachedAugmentTagThingDefCount = -1;

    private static List<FactionDef> cachedBaseFactionTemplates;

    private static int cachedBaseFactionDefCount = -1;

    private static readonly Dictionary<string, FactionExportDraft> PristinePresetDrafts = new Dictionary<string, FactionExportDraft>(StringComparer.OrdinalIgnoreCase);

    private static List<IconChoice> cachedAvailableFactionIcons;

    private static List<IconChoice> cachedAvailableIdeologyIcons;

    private static readonly Dictionary<PawnKindPickerRole, List<PawnKindDef>> CachedPawnKindsByRole = new Dictionary<PawnKindPickerRole, List<PawnKindDef>>();

    private static int cachedPawnKindCatalogDefCount = -1;

    private Vector2 templateListScroll;

    private Vector2 detailScroll;

    private FactionDef selectedPreset;

    private FactionExportDraft draft;

    private DraftSection draftSection = DraftSection.Identity;

    private string settlementWeightBuffer;

    private string requiredCountBuffer;

    private string startingCountBuffer;

    private string maxConfigurableCountBuffer;

    private string lastExportMessage = string.Empty;

    private Vector2 iconEditorScroll;

    private bool iconColorWheelDragging;

    private string selectedLoadoutId;

    private FactionExportDraft validationDraft;

    private FactionValidationResult cachedValidation;

    private FactionValidationScope cachedValidationScope;

    public FactionExporterWindow()
    {
        doCloseButton = false;
        doCloseX = true;
        absorbInputAroundWindow = true;
        closeOnClickedOutside = false;
        draggable = true;
        resizeable = true;
        WindowSizing.Configure(this, 940f, 560f);
    }

    public override Vector2 InitialSize => new Vector2(WindowWidth, WindowHeight);

    public override void WindowOnGUI()
    {
        base.WindowOnGUI();
        WindowSizing.Ensure(this, 940f, 560f);
    }

    public override void DoWindowContents(Rect inRect)
    {
        if (!WindowSizing.Ensure(this, 940f, 560f)) return;
        bool previousGuiChanged = GUI.changed;
        GUI.changed = false;
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, HeaderHeight), "Faction exporter tool");
        Text.Font = GameFont.Small;
        DrawExportActions(new Rect(inRect.x, inRect.y, inRect.width, HeaderHeight));

        float contentTop = inRect.y + HeaderHeight + 30f;

        List<FactionDef> templates = GetBaseFactionTemplates();
        if (selectedPreset == null || !templates.Contains(selectedPreset))
        {
            selectedPreset = templates.FirstOrDefault();
        }

        Rect contentRect = new Rect(inRect.x, contentTop, inRect.width, inRect.yMax - contentTop - 45f);
        if (draft == null)
        {
            Rect leftRect = new Rect(contentRect.x, contentRect.y, LeftWidth, contentRect.height);
            Rect detailRect = new Rect(leftRect.xMax + Gap, contentRect.y, contentRect.width - LeftWidth - Gap, contentRect.height);
            DrawTemplatePresetList(leftRect, templates);
            DrawDetailArea(detailRect, templates);
        }
        else
        {
            DrawDetailArea(contentRect, templates);
        }

        DrawBottomControls(new Rect(inRect.x, inRect.yMax - 35f, inRect.width, 32f));
        bool contentsChanged = GUI.changed;
        GUI.changed = previousGuiChanged || contentsChanged;
        if (contentsChanged && draftSection != DraftSection.Export)
        {
            InvalidateValidation();
        }
    }

    internal static void DrawReadOnlyNotice(Rect inRect)
    {
        Text.Font = GameFont.Medium;
        Widgets.Label(new Rect(inRect.x, inRect.y, inRect.width, 32f), "Faction exporter tool");
        Text.Font = GameFont.Small;
        Widgets.Label(new Rect(inRect.x, inRect.y + 42f, inRect.width, inRect.height - 42f), "Open the faction editor from the developer toolbar.");
    }
}

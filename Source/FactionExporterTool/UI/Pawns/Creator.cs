using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace FactionExporterTool;

public sealed partial class FactionExporterWindow
{
    private sealed partial class PawnKindEditorWindow : Window
    {
        private enum Page { Identity, Apparel, Weapons, Implants, Psycasting }
        private readonly FactionExporterWindow owner;
        private readonly FactionExportDraft faction;
        private readonly FactionPawnRoleDraft role;
        private readonly List<TabRecord> tabs;
        private Page page = Page.Identity;
        private Vector2 scroll;
        private Pawn preview;
        private bool menuPreview;
        private MenuPortrait menuPortrait;
        private string previewSource;
        private string previewNotice;
        private string previewXenotype;
        private FactionValidationResult previewValidation;
        private int previewSeed;
        private int previewWeaponTagCount = -1;
        private int previewApparelTagCount = -1;
        private Rot4 rotation = Rot4.South;
        private bool gearDirty = true;

        internal PawnKindEditorWindow(FactionExporterWindow owner, FactionExportDraft faction, FactionPawnRoleDraft role)
        {
            this.owner = owner;
            this.faction = faction;
            this.role = role;
            tabs = new List<TabRecord>
            {
                new TabRecord("Identity", () => SelectPage(Page.Identity), () => page == Page.Identity),
                new TabRecord("Apparel", () => SelectPage(Page.Apparel), () => page == Page.Apparel),
                new TabRecord("Weapons", () => SelectPage(Page.Weapons), () => page == Page.Weapons),
                new TabRecord("Implants", () => SelectPage(Page.Implants), () => page == Page.Implants),
                new TabRecord("Psycast", () => SelectPage(Page.Psycasting), () => page == Page.Psycasting)
            };
            doCloseX = true;
            draggable = true;
            resizeable = true;
            WindowSizing.Configure(this, 940f, 560f);
            absorbInputAroundWindow = true;
        }

        public override Vector2 InitialSize => owner.windowRect.size;

        public override void PreOpen()
        {
            base.PreOpen();
            GeneratePreview();
        }

        public override void PostClose()
        {
            ReleasePreview();
            base.PostClose();
        }

        public override void WindowOnGUI()
        {
            base.WindowOnGUI();
            WindowSizing.Ensure(this, 940f, 560f);
        }

        public override void DoWindowContents(Rect inRect)
        {
            if (owner.draft != faction || !faction.roles.Contains(role))
            {
                Widgets.Label(inRect, "This pawn type is no longer in the draft.");
                return;
            }
            if (!WindowSizing.Ensure(this, 940f, 560f)) return;
            bool previousChanged = GUI.changed;
            GUI.changed = false;
            Text.Font = GameFont.Medium;
            Widgets.Label(new Rect(0f, 0f, inRect.width - 24f, 32f), "Edit pawn type: " + role.label);
            Text.Font = GameFont.Small;
            float previewWidth = Math.Min(420f, inRect.width * 0.32f);
            Rect portrait = new Rect(0f, 42f, previewWidth, inRect.height - 82f);
            FactionValidationResult validation = owner.CurrentValidation(FactionValidationScope.Editor);
            DrawPreview(portrait, validation);
            Rect tabsRect = new Rect(previewWidth + 12f, 42f, inRect.width - previewWidth - 12f, 32f);
            TabDrawer.DrawTabs(tabsRect, tabs, maxTabWidth: tabsRect.width);
            Rect body = new Rect(tabsRect.x, tabsRect.yMax, tabsRect.width, inRect.height - tabsRect.yMax - 40f);
            Widgets.DrawMenuSection(body);
            Rect inner = body.ContractedBy(10f);
            float width = inner.width - 16f;
            Rect view = new Rect(0f, 0f, width, Math.Max(inner.height, PageHeight(width, validation)));
            scroll.y = Mathf.Clamp(scroll.y, 0f, Math.Max(0f, view.height - inner.height));
            Widgets.BeginScrollView(inner, ref scroll, view);
            float y = 0f;
            switch (page)
            {
                case Page.Identity: DrawIdentity(width, ref y); break;
                case Page.Apparel: DrawApparel(width, ref y); break;
                case Page.Weapons: DrawWeapons(width, ref y); break;
                case Page.Implants:
                    owner.DrawRoleHealthEditor(0f, width, ref y, role);
                    break;
                case Page.Psycasting:
                    owner.DrawRolePsycastEditor(0f, width, ref y, role);
                    break;
            }
            y += 12f;
            DrawRoleValidation(0f, width, ref y, role, validation);
            Widgets.EndScrollView();
            if (Widgets.ButtonText(new Rect(inRect.width - 100f, inRect.height - 30f, 100f, 28f), "Done")) Close();
            if (GUI.changed)
            {
                owner.InvalidateValidation();
                if (page == Page.Weapons || page == Page.Apparel) gearDirty = true;
            }
            GUI.changed |= previousChanged;
        }

        private void SelectPage(Page value) { page = value; scroll = Vector2.zero; }

        private float PageHeight(float width, FactionValidationResult validation)
        {
            float height = page switch
            {
                Page.Identity => 4f * 34f + WrappedTextHeight("Role and starting pawn determine which jobs and events this pawn can join.", width) + 8f + 4f * 42f
                    + StringChoiceListHeight(role.backstoryChildhoodCategoryNames) + 12f
                    + StringChoiceListHeight(role.backstoryAdulthoodCategoryNames) + 12f
                    + RoleSkillEditorHeight(role.skillRanges) + 12f
                    + RoleTraitEditorHeight(role.forcedTraits) + 12f
                    + RoleTraitEditorHeight(role.disallowedTraits) + 12f + RoleXenotypeEditorHeight(role),
                Page.Apparel => ApparelHeight(width),
                Page.Weapons => WeaponsHeight(width),
                Page.Implants => RoleHealthEditorHeight(role),
                _ => owner.RolePsycastEditorHeight(role)
            };
            return height + 12f + RoleValidationHeight(width, role, validation) + 8f;
        }

        private void DrawIdentity(float width, ref float y)
        {
            DrawEditorSection(width, ref y, "Pawn identity");
            owner.DrawTextEdit(width, ref y, "Name", ref role.label);
            DrawBehaviorChoice(width, ref y, "Role", role.pawnType, () => owner.ShowChangePawnTypeMenu(role));
            DrawBehaviorChoice(width, ref y, "Starting pawn", PawnKindLabel(role.sourcePawnKindDefName), () => owner.ShowSimpleDefMenu(
                "Choose starting pawn", DefDatabase<PawnKindDef>.AllDefsListForReading.Where(def => def.race?.race?.Humanlike == true),
                def => { role.sourcePawnKindDefName = def.defName; owner.InvalidateValidation(); }, "No pawn types are available"));
            float weight = role.commonality;
            owner.DrawFloatEdit(width, ref y, "Spawn weight", ref weight, ref role.commonalityBuffer, 0f, 9999f);
            if (weight != role.commonality) faction.SetRoleCommonality(role, weight);
            DrawBehaviorHelp(width, ref y, "Role and starting pawn determine which jobs and events this pawn can join.");
            DrawCharacter(width, ref y);
        }

        private void DrawCharacter(float width, ref float y)
        {
            DrawEditorSection(width, ref y, "Background");
            owner.DrawStringChoiceListEditorAt(0f, width, ref y, "Childhood backstories", role.backstoryChildhoodCategoryNames,
                () => owner.ShowAddBackstoryCategoryMenu(role, role.backstoryChildhoodCategoryNames, BackstorySlot.Childhood), BackstoryCategoryLabel);
            y += 12f;
            owner.DrawStringChoiceListEditorAt(0f, width, ref y, "Adult backstories", role.backstoryAdulthoodCategoryNames,
                () => owner.ShowAddBackstoryCategoryMenu(role, role.backstoryAdulthoodCategoryNames, BackstorySlot.Adulthood), BackstoryCategoryLabel);
            y += 12f;
            DrawEditorSection(width, ref y, "Skills and traits");
            owner.DrawRoleSkillEditor(0f, width, ref y, role);
            y += 12f;
            owner.DrawRoleTraitEditor(0f, width, ref y, "Required traits", role.forcedTraits, true);
            y += 12f;
            owner.DrawRoleTraitEditor(0f, width, ref y, "Blocked traits", role.disallowedTraits, false);
            y += 12f;
            DrawEditorSection(width, ref y, "Xenotypes");
            owner.DrawRoleXenotypeEditor(0f, width, ref y, role);
        }

        private static void DrawEditorSection(float width, ref float y, string label)
        {
            Rect heading = new Rect(0f, y + 6f, width, 28f);
            Widgets.DrawBoxSolid(heading, new Color(1f, 1f, 1f, 0.06f));
            Widgets.Label(new Rect(8f, heading.y + 2f, width - 16f, 24f), label);
            y += 42f;
        }
    }
}

using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using Verse;

namespace FactionExporterTool;

internal static class BigSmallPreview
{
    private sealed class Snapshot
    {
        internal object Cache;
        internal bool Building;
    }

    private static Api api;
    // Ephemeron ownership lets a discarded preview and its native cache be collected together.
    private static readonly ConditionalWeakTable<Pawn, Snapshot> snapshots = new();

    internal static void Install(Harmony harmony)
    {
        Type scaler = AccessTools.TypeByName("BigAndSmall.HumanoidPawnScaler");
        if (scaler == null) return;
        api = new Api(scaler.Assembly);
        foreach (string method in new[] { "GetCache", "GetCacheUltraSpeed", "GetInvalidateLater" })
            harmony.Patch(AccessTools.DeclaredMethod(scaler, method), prefix: Patch(nameof(CachePrefix)));
        harmony.Patch(AccessTools.DeclaredMethod(scaler, "ShedueleForceRegenerateSafe"), prefix: Patch(nameof(QueuePrefix)));
        harmony.Patch(api.Size, transpiler: Patch(nameof(SizeClock)));
        harmony.Patch(AccessTools.DeclaredMethod(api.Assembly.GetType("BigAndSmall.StatWorker_MaxNutritionFromSize", true), "SetTemporaryStatCache"),
            prefix: Patch(nameof(QueuePrefix)));
    }

    private static HarmonyMethod Patch(string name) => new(typeof(BigSmallPreview), name);

    private static bool CachePrefix(Pawn pawn, ref object __result)
    {
        if (!MenuPreviewScope.Contains(pawn)) return true;
        Snapshot snapshot = snapshots.GetOrCreateValue(pawn);
        if (snapshot.Cache == null) Refresh(pawn);
        __result = snapshot.Cache;
        return false;
    }

    private static bool QueuePrefix(Pawn pawn) => !MenuPreviewScope.Contains(pawn);

    internal static void Release(Pawn pawn)
    {
        if (api == null || !snapshots.TryGetValue(pawn, out Snapshot snapshot)) return;
        foreach (FieldInfo field in api.Placeholders)
            if (ReferenceEquals(field.GetValue(null), snapshot.Cache)) field.SetValue(null, api.DefaultCache.GetValue(null));
        snapshots.Remove(pawn);
    }

    internal static void Refresh(Pawn pawn)
    {
        if (api == null || !MenuPreviewScope.Contains(pawn)) return;
        Snapshot snapshot = snapshots.GetOrCreateValue(pawn);
        if (snapshot.Building) return;
        snapshot.Cache ??= api.Constructor.Invoke(new object[] { pawn });
        snapshot.Building = true;
        bool complete = false;
        try
        {
            api.Fill(snapshot.Cache, pawn);
            complete = true;
        }
        finally
        {
            snapshot.Building = false;
            if (!complete) Release(pawn);
        }
    }

    private static int Ticks(object cache) => MenuPreviewScope.Contains((Pawn)api.Fields["pawn"].GetValue(cache)) ? 0 : Find.TickManager.TicksGame;

    private static IEnumerable<CodeInstruction> SizeClock(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = instructions.ToList();
        MethodInfo manager = AccessTools.PropertyGetter(typeof(Find), nameof(Find.TickManager));
        MethodInfo ticks = AccessTools.PropertyGetter(typeof(TickManager), nameof(TickManager.TicksGame));
        int replacements = 0;
        for (int i = 0; i < code.Count - 1; i++)
        {
            if (!code[i].Calls(manager) || !code[i + 1].Calls(ticks)) continue;
            code[i].opcode = OpCodes.Ldarg_0;
            code[i].operand = null;
            code[i + 1].opcode = OpCodes.Call;
            code[i + 1].operand = AccessTools.DeclaredMethod(typeof(BigSmallPreview), nameof(Ticks));
            replacements++;
        }
        if (replacements != 1) throw new InvalidOperationException("Big and Small preview size integration expected one game-clock read.");
        return code;
    }

    private sealed class Api
    {
        internal readonly Assembly Assembly;
        internal readonly ConstructorInfo Constructor;
        internal readonly MethodInfo Size;
        internal readonly Dictionary<string, FieldInfo> Fields;
        internal readonly FieldInfo[] Placeholders;
        internal readonly FieldInfo DefaultCache;
        private readonly Dictionary<string, FieldInfo> extensionFields;
        private readonly MethodInfo extensions;
        private readonly MethodInfo graphics;
        private readonly MethodInfo bodySize;
        private readonly MethodInfo headSize;
        private readonly MethodInfo headOffset;
        private readonly MethodInfo worldOffset;
        private readonly MethodInfo offsets;
        private readonly Type drawList;

        internal Api(Assembly assembly)
        {
            Assembly = assembly;
            Type cache = assembly.GetType("BigAndSmall.BSCache", true);
            Constructor = cache.GetConstructor(new[] { typeof(Pawn) });
            DefaultCache = AccessTools.Field(cache, "defaultCache");
            Type holders = assembly.GetType("BigAndSmall.BSCacheExtensions", true);
            Placeholders = new[] { AccessTools.Field(holders, "_placeholderCache"), AccessTools.Field(holders, "_placeholderCacheThreaded") };
            Fields = cache.GetFields(BindingFlags.Public | BindingFlags.Instance).ToDictionary(field => field.Name);
            extensionFields = assembly.GetType("BigAndSmall.PawnExtension", true).GetFields(BindingFlags.Public | BindingFlags.Instance).ToDictionary(field => field.Name);
            Size = AccessTools.DeclaredMethod(cache, "CalculateSize");
            extensions = AccessTools.DeclaredMethod(assembly.GetType("BigAndSmall.ModExtHelper", true), "GetAllPawnExtensions",
                new[] { typeof(Pawn), typeof(List<Type>), typeof(List<Type>), typeof(bool), typeof(bool), typeof(bool) });
            graphics = AccessTools.DeclaredMethod(cache, "ReevaluateGraphics");
            bodySize = AccessTools.DeclaredMethod(cache, "GetBodyRenderSize");
            headSize = AccessTools.DeclaredMethod(cache, "GetHeadRenderSize");
            headOffset = AccessTools.DeclaredMethod(cache, "CalculateHeadOffset");
            worldOffset = AccessTools.DeclaredMethod(cache, "SetWorldOffset");
            offsets = AccessTools.DeclaredMethod(assembly.GetType("BigAndSmall.BSDrawDataExtentions", true), "GetCombinedOffsetsByRot");
            drawList = offsets.GetParameters()[0].ParameterType;
        }

        internal void Fill(object cache, Pawn pawn)
        {
            object nativeExtensions = extensions.Invoke(null, new object[] { pawn, null, null, true, false, true });
            object[] ext = ((IEnumerable)nativeExtensions).Cast<object>().ToArray();
            object Value(object extension, string name) => extensionFields[name].GetValue(extension);
            bool Any(string name) => ext.Any(extension => (bool)Value(extension, name));
            float Sum(string name) => ext.Sum(extension => (float)Value(extension, name));
            float Average(string name, float fallback)
            {
                float[] values = ext.Select(extension => Value(extension, name)).OfType<float>().ToArray();
                return values.Length == 0 ? fallback : values.Average();
            }
            void Set(string name, object value) => Fields[name].SetValue(cache, value);
            Set("isJunkCache", false);
            Set("isHumanlike", pawn.RaceProps.Humanlike);
            Set("originalThing", pawn.def);
            Set("developmentalStage", pawn.DevelopmentalStage);
            uint index = (uint)Fields["changeIndex"].GetValue(cache);
            Set("changeIndex", index == uint.MaxValue ? 1u : index + 1u);
            Set("recordedActiveGenes", new HashSet<Gene>(pawn.genes.GenesListForReading.Where(gene => gene.Active)));
            Set("preventHeadScaling", Any("preventHeadScaling"));
            Set("bodyConstantHeadScale", Any("bodyConstantHeadScale"));
            Set("bodyConstantHeadScaleBigOnly", Any("bodyConstantHeadScaleBigOnly"));
            float factor = Average("preventHeadScalingFactor", 1f);
            Set("preventHeadScalingFactor", factor);
            Set("preventHeadOffsetFactor", Average("preventHeadOffsetFactor", factor));
            Set("hideHumanlikeRenderNodes", Any("hideHumanlikeRenderNodes"));
            Set("facialAnimationDisabled", Any("disableFacialAnimations"));
            Set("facialAnimDisabler", ext.Select(extension => Value(extension, "facialDisabler")).FirstOrDefault(value => value != null));
            Set("bodyPosOffset", Sum("bodyPosOffset"));
            graphics.Invoke(cache, new object[] { null, null });
            Size.Invoke(cache, new[] { (object)pawn.DevelopmentalStage, nativeExtensions, false });
            Set("bodyRenderSize", bodySize.Invoke(cache, null));
            Set("headRenderSize", headSize.Invoke(cache, null));
            float position = (float)headOffset.Invoke(cache, new object[] { 1f + Sum("headPosMultiplier") });
            Set("headPositionMultiplier", position);
            worldOffset.Invoke(cache, null);
            object Combined(string name, float multiplier)
            {
                IList values = (IList)Activator.CreateInstance(drawList);
                foreach (object item in ext.Select(extension => Value(extension, name)).Where(value => value != null)) values.Add(item);
                return offsets.Invoke(null, new object[] { values, multiplier });
            }
            object head = Combined("headDrawData", position);
            Set("complexHeadOffsets", head);
            Set("hasComplexHeadOffsets", head != null);
            Set("complexBodyOffsets", Combined("bodyDrawData", 1f));
            Set("approximatelyNoChange", false);
        }
    }
}

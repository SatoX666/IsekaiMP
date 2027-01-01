using System;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.IO;
using System.Xml.Serialization;
using HarmonyLib;
using Multiplayer.API;
using Verse;
using RimWorld;
using IsekaiLeveling;
using IsekaiLeveling.MobRanking;
using IsekaiLeveling.SkillTree;
using IsekaiLeveling.Effects;
using IsekaiLeveling.UI;
using IsekaiLeveling.CharacterForge;

namespace IsekaiMP.Leveling
{
    [StaticConstructorOnStartup]
    public static class Bootstrap
    {
        static Bootstrap()
        {
            if (!MP.enabled) return;
            foreach (var pair in new[] {
                new { type = typeof(PawnStatGenerator), name = "random" },
                new { type = typeof(IsekaiLeveling.MobRanking.RaidRankSystem), name = "random" },
                new { type = typeof(IsekaiLeveling.SkillTree.TreeAutoAssigner), name = "rng" } })
            {
                var field = AccessTools.Field(pair.type, pair.name);
                if (field == null) { Log.Error("[Isekai MP] Missing RNG field: " + pair.type + "." + pair.name); continue; }
                try { field.SetValue(null, new GameRandom()); }
                catch (Exception e) { Log.Error("[Isekai MP] RNG redirect failed: " + e); }
            }
            foreach (var m in typeof(Commands).GetMethods(BindingFlags.Public | BindingFlags.Static))
                MP.RegisterSyncMethod(m);
            new Harmony("sato.isekai.mp.leveling").PatchAll(typeof(Bootstrap).Assembly);
        }
    }

    internal sealed class GameRandom : Random
    {
        public override int Next() => Rand.Range(0, int.MaxValue);
        public override int Next(int maxValue) => maxValue == 0 ? 0 : Rand.Range(0, maxValue);
        public override int Next(int minValue, int maxValue) => Rand.Range(minValue, maxValue);
        public override double NextDouble() => Rand.Value;
        public override void NextBytes(byte[] buffer)
        {
            for (int i = 0; i < buffer.Length; i++) buffer[i] = (byte)Rand.Range(0, 256);
        }
    }
    internal static class Owners
    {
        static readonly ConditionalWeakTable<object, ThingComp> owners = new ConditionalWeakTable<object, ThingComp>();
        static void Add(object key, ThingComp comp)
        {
            if (key == null) return;
            owners.Remove(key); owners.Add(key, comp);
        }
        internal static void Bind(ThingComp comp)
        {
            if (comp is IsekaiComponent i) { Add(i.stats, i); Add(i.passiveTree, i); }
            if (comp is MobRankComponent m) Add(m.stats, m);
        }
        internal static ThingComp Find(object key)
        {
            if (key != null && owners.TryGetValue(key, out var owner)) return owner;
            Log.ErrorOnce("[Isekai MP] Cannot resolve owner of a UI action; action was not sent.", 743211);
            return null;
        }
        internal static IsekaiStatAllocation Stats(Pawn p, bool mob) =>
            mob ? p?.TryGetComp<MobRankComponent>()?.stats : p?.TryGetComp<IsekaiComponent>()?.stats;
    }

    public static class Commands
    {
        public static void Allocate(Pawn p, bool mob, int stat, int amount)
        {
            if (stat < 0 || stat > 5 || amount < 1) return;
            Owners.Stats(p, mob)?.AllocatePoints((IsekaiStatType)stat, Math.Min(amount, 9999));
            if (!mob && p != null) PawnStatGenerator.UpdateRankTraitFromStats(p, p.TryGetComp<IsekaiComponent>());
        }
        public static void ApplyStats(Pawn p, bool mob, int str, int vit, int dex, int intel, int wis, int cha, bool god)
        {
            var stats = Owners.Stats(p, mob);
            if (stats == null) return;
            var values = new[] { str, dex, vit, intel, wis, cha };
            if (god && Prefs.DevMode && DebugSettings.godMode)
            {
                for (int i = 0; i < values.Length; i++) stats.SetStat((IsekaiStatType)i, values[i]);
            }
            else
            {
                int total = 0;
                for (int i = 0; i < values.Length; i++)
                {
                    int delta = values[i] - stats.GetStat((IsekaiStatType)i);
                    if (delta < 0 || values[i] > IsekaiStatAllocation.GetEffectiveMaxStat()) return;
                    total += delta;
                }
                if (total > stats.availableStatPoints) return;
                for (int i = 0; i < values.Length; i++)
                    stats.AllocatePoints((IsekaiStatType)i, values[i] - stats.GetStat((IsekaiStatType)i));
            }
            if (!mob && p != null) PawnStatGenerator.UpdateRankTraitFromStats(p, p.TryGetComp<IsekaiComponent>());
        }
        public static void Unlock(Pawn p, string node, bool chain, bool quiet)
        {
            var tree = p?.TryGetComp<IsekaiComponent>()?.passiveTree;
            if (tree == null || node == null) return;
            if (chain) tree.TryUnlockChain(node, p, out _, out _);
            else tree.Unlock(node, p, quiet);
        }
        public static void Respec(Pawn p, bool full)
        {
            var tree = p?.TryGetComp<IsekaiComponent>()?.passiveTree;
            if (full) tree?.FullRespec(); else tree?.Respec();
        }
        public static void Distribute(Pawn p) => p?.TryGetComp<IsekaiComponent>()?.AutoDistributeByClass();
        public static void SetAuto(Pawn p, bool value)
        {
            var c = p?.TryGetComp<IsekaiComponent>();
            if (c != null) c.autoDistributeStats = value;
        }
        public static void SetAura(Pawn p, int mode, string constellation)
        {
            var c = p?.TryGetComp<IsekaiComponent>();
            if (c == null) return;
            c.auraDisplayMode = (AuraDisplayMode)mode;
            if (c.auraDisplayMode == AuraDisplayMode.Constellation) c.auraConstellation = constellation;
        }
        public static void ApplyCharacter(Pawn p, string xml, bool locked)
        {
            if (p == null || xml == null) return;
            using (var reader = new StringReader(xml))
                IsekaiCharacterForge.Apply(p, (IsekaiCharacterSpec)CharacterCodec.Serializer.Deserialize(reader), locked);
        }
        public static void LockCharacter(Pawn p, bool locked) => IsekaiCharacterForge.SetLocked(p, locked);
    }
    internal static class CharacterCodec
    {
        internal static readonly XmlSerializer Serializer = new XmlSerializer(typeof(IsekaiCharacterSpec));
        internal static string Encode(IsekaiCharacterSpec spec)
        {
            using (var writer = new StringWriter()) { Serializer.Serialize(writer, spec); return writer.ToString(); }
        }
    }
    [HarmonyPatch(typeof(IsekaiCharacterForge), nameof(IsekaiCharacterForge.Apply))]
    static class CharacterPatch
    {
        static bool Prefix(Pawn pawn, IsekaiCharacterSpec spec, bool thenLock)
        {
            if (!MP.InInterface) return true;
            if (pawn != null && spec != null) Commands.ApplyCharacter(pawn, CharacterCodec.Encode(spec), thenLock);
            return false;
        }
    }
    [HarmonyPatch(typeof(IsekaiCharacterForge), nameof(IsekaiCharacterForge.SetLocked))]
    static class LockPatch
    {
        static bool Prefix(Pawn pawn, bool locked)
        {
            if (!MP.InInterface) return true;
            if (pawn != null) Commands.LockCharacter(pawn, locked);
            return false;
        }
    }
    [HarmonyPatch]
    static class StatsWindowPatch
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(Window_StatsAttribution), "ApplyChanges");
            yield return AccessTools.Method(typeof(Window_CreatureStats), "ApplyChanges");
        }
        static bool Prefix(object __instance)
        {
            if (!MP.InInterface) return true;
            var t = Traverse.Create(__instance);
            var p = t.Field("pawn").GetValue<Pawn>();
            Commands.ApplyStats(p, __instance is Window_CreatureStats,
                t.Field("pendingSTR").GetValue<int>(), t.Field("pendingVIT").GetValue<int>(),
                t.Field("pendingDEX").GetValue<int>(), t.Field("pendingINT").GetValue<int>(),
                t.Field("pendingWIS").GetValue<int>(), t.Field("pendingCHA").GetValue<int>(),
                Prefs.DevMode && DebugSettings.godMode);
            return false;
        }
    }
    [HarmonyPatch(typeof(PawnStatGenerator), nameof(PawnStatGenerator.UpdateRankTraitFromStats))]
    static class RankTraitPatch
    {
        static bool Prefix() => !MP.InInterface;
    }

    [HarmonyPatch]
    static class BindPatch
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            foreach (var t in new[] { typeof(IsekaiComponent), typeof(MobRankComponent) })
            {
                foreach (var ctor in t.GetConstructors()) yield return ctor;
                var load = AccessTools.DeclaredMethod(t, "PostExposeData");
                if (load != null) yield return load;
            }
        }
        static void Postfix(ThingComp __instance) => Owners.Bind(__instance);
    }
    [HarmonyPatch(typeof(IsekaiStatAllocation), nameof(IsekaiStatAllocation.AllocatePoint))]
    static class AllocateOnePatch
    {
        static bool Prefix(IsekaiStatAllocation __instance, IsekaiStatType stat, ref bool __result)
        {
            if (!MP.InInterface) return true;
            var owner = Owners.Find(__instance);
            __result = owner?.parent is Pawn && __instance.availableStatPoints > 0 &&
                __instance.GetStat(stat) < IsekaiStatAllocation.GetEffectiveMaxStat();
            if (__result) Commands.Allocate((Pawn)owner.parent, owner is MobRankComponent, (int)stat, 1);
            return false;
        }
    }
    [HarmonyPatch(typeof(IsekaiStatAllocation), nameof(IsekaiStatAllocation.AllocatePoints))]
    static class AllocateManyPatch
    {
        static bool Prefix(IsekaiStatAllocation __instance, IsekaiStatType stat, int amount, ref int __result)
        {
            if (!MP.InInterface) return true;
            var owner = Owners.Find(__instance);
            __result = Math.Max(0, Math.Min(amount, Math.Min(__instance.availableStatPoints,
                IsekaiStatAllocation.GetEffectiveMaxStat() - __instance.GetStat(stat))));
            if (owner?.parent is Pawn p && __result > 0) Commands.Allocate(p, owner is MobRankComponent, (int)stat, __result);
            else __result = 0;
            return false;
        }
    }
    [HarmonyPatch(typeof(PassiveTreeTracker), nameof(PassiveTreeTracker.Unlock))]
    static class UnlockPatch
    {
        static bool Prefix(PassiveTreeTracker __instance, string nodeId, Pawn pawn, bool quiet, ref bool __result)
        {
            if (!MP.InInterface) return true;
            var p = pawn ?? Owners.Find(__instance)?.parent as Pawn;
            __result = p != null && __instance.CanUnlock(nodeId, p);
            if (__result) Commands.Unlock(p, nodeId, false, quiet);
            return false;
        }
    }
    [HarmonyPatch(typeof(PassiveTreeTracker), nameof(PassiveTreeTracker.TryUnlockChain))]
    static class ChainPatch
    {
        static bool Prefix(PassiveTreeTracker __instance, string targetNodeId, Pawn pawn,
            ref int pointsSpent, ref string failReason, ref int __result)
        {
            if (!MP.InInterface) return true;
            var p = pawn ?? Owners.Find(__instance)?.parent as Pawn;
            var chain = __instance.FindUnlockChain(targetNodeId);
            pointsSpent = 0; __result = 0; failReason = "noroute";
            if (p == null || chain == null || chain.Count == 0) return false;
            int cost = __instance.ChainCost(chain);
            if (cost > __instance.availablePoints) { failReason = cost + "|" + chain.Count; return false; }
            Commands.Unlock(p, targetNodeId, true, false);
            pointsSpent = cost; __result = chain.Count; failReason = null;
            return false;
        }
    }
    [HarmonyPatch]
    static class RespecPatch
    {
        static MethodBase TargetMethod() => AccessTools.Method(typeof(PassiveTreeTracker), nameof(PassiveTreeTracker.Respec));
        static bool Prefix(PassiveTreeTracker __instance)
        {
            if (!MP.InInterface) return true;
            var p = Owners.Find(__instance)?.parent as Pawn;
            if (p != null) Commands.Respec(p, false);
            return false;
        }
    }
    [HarmonyPatch(typeof(PassiveTreeTracker), nameof(PassiveTreeTracker.FullRespec))]
    static class FullRespecPatch
    {
        static bool Prefix(PassiveTreeTracker __instance, ref int __result)
        {
            if (!MP.InInterface) return true;
            var p = Owners.Find(__instance)?.parent as Pawn;
            if (p != null) Commands.Respec(p, true);
            __result = 0;
            return false;
        }
    }
    [HarmonyPatch(typeof(IsekaiComponent), nameof(IsekaiComponent.AutoDistributeByClass))]
    static class DistributePatch
    {
        static bool Prefix(IsekaiComponent __instance)
        {
            if (!MP.InInterface) return true;
            if (__instance.Pawn != null) Commands.Distribute(__instance.Pawn);
            return false;
        }
    }
    [HarmonyPatch]
    static class TogglePatch
    {
        static IEnumerable<MethodBase> TargetMethods()
        {
            yield return AccessTools.Method(typeof(ITab_IsekaiStats), "FillTab");
        }
        sealed class Snapshot { public IsekaiComponent comp; public bool value; }
        static void Prefix(ITab_IsekaiStats __instance, out Snapshot __state)
        {
            __state = null;
            if (!MP.InInterface) return;
            var p = Traverse.Create(__instance).Property("SelPawn").GetValue<Pawn>();
            var c = p?.TryGetComp<IsekaiComponent>();
            if (c != null) __state = new Snapshot { comp = c, value = c.autoDistributeStats };
        }
        static void Postfix(Snapshot __state)
        {
            if (__state == null || __state.comp.autoDistributeStats == __state.value) return;
            var c = __state.comp;
            bool desired = c.autoDistributeStats;
            c.autoDistributeStats = __state.value;
            if (c.Pawn != null) Commands.SetAuto(c.Pawn, desired);
        }
    }
    [HarmonyPatch(typeof(ITab_IsekaiStats), "OpenAuraMenu")]
    static class AuraMenuPatch
    {
        static bool Prefix(IsekaiComponent comp)
        {
            if (!MP.InInterface) return true;
            var opts = new List<FloatMenuOption>();
            var trees = comp.passiveTree?.GetEnteredTrees();
            if (trees != null) foreach (var tree in trees)
            {
                string tc = tree.treeClass;
                opts.Add(new FloatMenuOption(tc, () => Commands.SetAura(comp.Pawn, (int)AuraDisplayMode.Constellation, tc)));
            }
            opts.Add(new FloatMenuOption("Isekai_AuraDisplay_DefaultFlame".Translate(),
                () => Commands.SetAura(comp.Pawn, (int)AuraDisplayMode.DefaultFlame, null)));
            opts.Add(new FloatMenuOption("Isekai_AuraDisplay_None".Translate(),
                () => Commands.SetAura(comp.Pawn, (int)AuraDisplayMode.None, null)));
            Find.WindowStack.Add(new FloatMenu(opts));
            return false;
        }
    }
}

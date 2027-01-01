using System;
using System.IO;
using System.Reflection;
using HarmonyLib;
using Multiplayer.API;
using Verse;
using ManaOdyssey;
using ManaOdyssey.Core;
using ManaOdyssey.Forge;

namespace IsekaiMP.Mana
{
    [StaticConstructorOnStartup]
    public static class Bootstrap
    {
        static Bootstrap()
        {
            if (!MP.enabled) return;
            foreach (var m in typeof(Commands).GetMethods(BindingFlags.Public | BindingFlags.Static))
                MP.RegisterSyncMethod(m);
            new Harmony("sato.isekai.mp.mana").PatchAll(typeof(Bootstrap).Assembly);
        }
    }

    public static class Commands
    {
        public static void Learn(Pawn p, string affinity, string id)
        {
            var tree = MagicTree.For(affinity);
            var node = tree?.NodeById(id);
            if (node != null) p?.TryGetComp<CompManaCore>()?.Learn(tree, node);
        }
        public static void Attune(Pawn p, string key) => p?.TryGetComp<CompManaCore>()?.Attune(key);
        public static void Read(Pawn p, SpellDef spell) => p?.TryGetComp<CompManaCore>()?.LearnFromGrimoire(spell);
        public static void Hidden(Pawn p, SpellDef spell) => p?.TryGetComp<CompManaCast>()?.ToggleHidden(spell);
        public static void Auto(Pawn p, SpellDef spell) => p?.TryGetComp<CompManaCast>()?.ToggleAuto(spell);
        public static void Cast(Pawn p, SpellDef spell, LocalTargetInfo a, LocalTargetInfo b)
        {
            if (p == null || spell == null || !p.Spawned) return;
            var ctx = ManaCastUtility.ContextFor(p, spell);
            Order.Invoke(null, new object[] { ctx, a, b });
        }
        internal static readonly MethodInfo Order = AccessTools.Method(typeof(ManaAim), "Order");
        public static void Inscribe(Pawn p, string data)
        {
            if (p == null || data == null) return;
            GameComponent_Spellforge.Get?.Inscribe(RecipeCodec.Decode(data), p);
        }
        public static void Delete(Pawn p, int id)
        {
            var forge = GameComponent_Spellforge.Get;
            if (forge == null) return;
            foreach (var r in forge.BookOf(p))
                if (r.id == id) { forge.Delete(r); return; }
        }
    }

    [HarmonyPatch(typeof(CompManaCore), nameof(CompManaCore.Learn))]
    static class LearnPatch
    {
        static bool Prefix(CompManaCore __instance, MagicTree tree, MagicTree.Node node, ref bool __result)
        {
            if (!MP.InInterface) return true;
            __result = tree != null && node != null && tree.CanLearn(__instance, node);
            if (__result) Commands.Learn(__instance.parent as Pawn, tree.affinity, node.id);
            return false;
        }
    }
    [HarmonyPatch(typeof(CompManaCore), nameof(CompManaCore.Attune))]
    static class AttunePatch
    {
        static bool Prefix(CompManaCore __instance, string key, ref bool __result)
        {
            if (!MP.InInterface) return true;
            __result = __instance.CanAttune(key);
            if (__result) Commands.Attune(__instance.parent as Pawn, key);
            return false;
        }
    }
    [HarmonyPatch(typeof(CompManaCore), nameof(CompManaCore.LearnFromGrimoire))]
    static class ReadPatch
    {
        static bool Prefix(CompManaCore __instance, SpellDef spell, ref bool __result)
        {
            if (!MP.InInterface) return true;
            __result = __instance.CanRead(spell).Accepted;
            if (__result) Commands.Read(__instance.parent as Pawn, spell);
            return false;
        }
    }
    [HarmonyPatch(typeof(CompManaCast), nameof(CompManaCast.ToggleHidden))]
    static class HiddenPatch
    {
        static bool Prefix(CompManaCast __instance, SpellDef spell, ref bool __result)
        {
            if (!MP.InInterface) return true;
            __result = !__instance.hidden.Contains(spell);
            Commands.Hidden(__instance.parent as Pawn, spell);
            return false;
        }
    }
    [HarmonyPatch(typeof(CompManaCast), nameof(CompManaCast.ToggleAuto))]
    static class AutoPatch
    {
        static bool Prefix(CompManaCast __instance, SpellDef spell, ref bool __result)
        {
            if (!MP.InInterface) return true;
            __result = !__instance.IsAuto(spell);
            Commands.Auto(__instance.parent as Pawn, spell);
            return false;
        }
    }
    [HarmonyPatch]
    static class OrderPatch
    {
        static MethodBase TargetMethod() => Commands.Order;
        static bool Prefix(SpellContext ctx, LocalTargetInfo a, LocalTargetInfo b)
        {
            if (!MP.InInterface) return true;
            Commands.Cast(ctx.caster, ctx.spell, a, b);
            return false;
        }
    }
    [HarmonyPatch(typeof(GameComponent_Spellforge), nameof(GameComponent_Spellforge.Delete))]
    static class DeletePatch
    {
        static bool Prefix(SpellRecipe r, ref bool __result)
        {
            if (!MP.InInterface) return true;
            __result = r?.owner != null;
            if (__result) Commands.Delete(r.owner, r.id);
            return false;
        }
    }
    [HarmonyPatch]
    static class InscribePatch
    {
        static MethodBase TargetMethod() => AccessTools.Method("ManaOdyssey.Hud.Window_Spellforge:Inscribe");
        static bool Prefix(object __instance)
        {
            if (!MP.InInterface) return true;
            var t = Traverse.Create(__instance);
            var p = t.Field("pawn").GetValue<Pawn>();
            var r = t.Field("recipe").GetValue<SpellRecipe>();
            if (p != null && r != null && GameComponent_Spellforge.CannotInscribe(r, p) == null)
                Commands.Inscribe(p, RecipeCodec.Encode(r));
            return false;
        }
    }
    [HarmonyPatch]
    static class ForgeBookPatch
    {
        static MethodBase TargetMethod() => AccessTools.Method("ManaOdyssey.Hud.Window_Spellforge:DoWindowContents");
        static void Prefix(object __instance)
        {
            if (!MP.IsInMultiplayer) return;
            var t = Traverse.Create(__instance);
            var p = t.Field("pawn").GetValue<Pawn>();
            var forge = GameComponent_Spellforge.Get;
            if (p == null || forge == null) return;
            var old = t.Field("book").GetValue<System.Collections.Generic.List<SpellRecipe>>();
            var current = forge.BookOf(p);
            bool same = old != null && old.Count == current.Count;
            if (same)
                for (int i = 0; i < old.Count; i++)
                    if (old[i].id != current[i].id) { same = false; break; }
            if (same) return;
            var selected = t.Field("lookedAt").GetValue<SpellRecipe>();
            bool added = old != null && current.Count > old.Count;
            t.Field("book").SetValue(current);
            if (added && current.Count > 0) t.Field("lookedAt").SetValue(current[current.Count - 1]);
            else if (selected != null && !current.Exists(r => r.id == selected.id)) t.Field("lookedAt").SetValue(null);
            t.Field("version").SetValue(t.Field("version").GetValue<int>() + 1);
        }
    }
    internal static class RecipeCodec
    {
        internal static string Encode(SpellRecipe r)
        {
            using (var stream = new MemoryStream())
            using (var w = new BinaryWriter(stream))
            {
                w.Write(r.tier); w.Write(r.speed);
                for (int i = 0; i < 3; i++) w.Write(r.words[i] ?? "");
                w.Write(r.links.Count);
                foreach (var l in r.links)
                {
                    w.Write(l.affinity ?? ""); w.Write((int)l.form); w.Write(l.look ?? "");
                    w.Write(l.focus); w.Write(l.n); w.Write(l.rider); w.Write(l.style);
                }
                w.Flush();
                return Convert.ToBase64String(stream.ToArray());
            }
        }
        internal static SpellRecipe Decode(string data)
        {
            using (var r = new BinaryReader(new MemoryStream(Convert.FromBase64String(data))))
            {
                var result = new SpellRecipe { tier = r.ReadInt32(), speed = r.ReadInt32() };
                for (int i = 0; i < 3; i++) { var s = r.ReadString(); result.words[i] = s.Length == 0 ? null : s; }
                int count = r.ReadInt32();
                if (count < 1 || count > 3) throw new InvalidDataException("Invalid spell link count");
                for (int i = 0; i < count; i++)
                {
                    var l = new SpellLink { affinity = r.ReadString(), form = (Form)r.ReadInt32(), look = r.ReadString(),
                        focus = r.ReadInt32(), n = r.ReadInt32(), rider = r.ReadInt32(), style = r.ReadInt32() };
                    if (l.look.Length == 0) l.look = null;
                    result.links.Add(l);
                }
                return result;
            }
        }
    }
}

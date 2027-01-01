using System.Reflection;
using System.Collections.Generic;
using RimWorld;
using HarmonyLib;
using Multiplayer.API;
using Verse;
using IsekaiCreatures.Taming;

namespace IsekaiMP.Creatures
{
    [StaticConstructorOnStartup]
    public static class Bootstrap
    {
        static Bootstrap()
        {
            if (!MP.enabled) return;
            foreach (var m in typeof(Commands).GetMethods(BindingFlags.Public | BindingFlags.Static))
                MP.RegisterSyncMethod(m);
            new Harmony("sato.isekai.mp.creatures").PatchAll(typeof(Bootstrap).Assembly);
        }
    }
    public static class Commands
    {
        internal static bool IsCreatureOrder(DesignationDef def) =>
            def != null && (def.defName == "IsekaiTameBeast" || def.defName == "IsekaiSealCreature");
        public static void Designate(Thing thing, string defName, bool add)
        {
            if (thing?.Map == null) return;
            var def = DefDatabase<DesignationDef>.GetNamedSilentFail(defName);
            if (!IsCreatureOrder(def)) return;
            var dm = thing.Map.designationManager;
            var existing = dm.DesignationOn(thing, def);
            if (add && existing == null) dm.AddDesignation(new Designation(thing, def));
            else if (!add && existing != null) dm.RemoveDesignation(existing);
        }
        public static void Draft(Pawn pawn, bool drafted)
        {
            if (pawn?.drafter != null) pawn.drafter.Drafted = drafted;
        }
        public static void Absorb(Pawn beast) => IsekaiTaming.OrderAbsorbNearestCore(beast);
    }
    [HarmonyPatch]
    static class DraftPatch
    {
        static MethodBase TargetMethod() => AccessTools.Method(typeof(Pawn_GetGizmos_Pet_Patch), "WithDraftToggle");
        static IEnumerable<Gizmo> Postfix(IEnumerable<Gizmo> __result, Pawn pawn)
        {
            foreach (var gizmo in __result)
            {
                if (MP.InInterface && gizmo is Command_Toggle toggle && toggle.hotKey == KeyBindingDefOf.Command_ColonistDraft)
                    toggle.toggleAction = () => Commands.Draft(pawn, !pawn.Drafted);
                yield return gizmo;
            }
        }
    }
    [HarmonyPatch(typeof(DesignationManager), nameof(DesignationManager.AddDesignation))]
    static class AddPatch
    {
        static bool Prefix(Designation newDes)
        {
            if (!MP.InInterface || !Commands.IsCreatureOrder(newDes?.def)) return true;
            var thing = newDes.target.Thing;
            if (thing != null) Commands.Designate(thing, newDes.def.defName, true);
            return false;
        }
    }
    [HarmonyPatch(typeof(DesignationManager), nameof(DesignationManager.RemoveDesignation))]
    static class RemovePatch
    {
        static bool Prefix(Designation des)
        {
            if (!MP.InInterface || !Commands.IsCreatureOrder(des?.def)) return true;
            var thing = des.target.Thing;
            if (thing != null) Commands.Designate(thing, des.def.defName, false);
            return false;
        }
    }
    [HarmonyPatch(typeof(IsekaiTaming), nameof(IsekaiTaming.OrderAbsorbNearestCore))]
    static class AbsorbPatch
    {
        static bool Prefix(Pawn beast)
        {
            if (!MP.InInterface) return true;
            Commands.Absorb(beast);
            return false;
        }
    }
}

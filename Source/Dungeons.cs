using System.Collections.Generic;
using System.Reflection;
using System.Linq;
using HarmonyLib;
using Multiplayer.API;
using Verse;
using Verse.AI;
using RimWorld;
using IsekaiDungeons;

namespace IsekaiMP.Dungeons
{
    [StaticConstructorOnStartup]
    public static class Bootstrap
    {
        static Bootstrap()
        {
            if (!MP.enabled) return;
            foreach (var m in typeof(Commands).GetMethods(BindingFlags.Public | BindingFlags.Static))
                MP.RegisterSyncMethod(m);
            new Harmony("sato.isekai.mp.dungeons").PatchAll(typeof(Bootstrap).Assembly);
        }
    }
    public static class Commands
    {
        internal static readonly MethodInfo LeaveMethod = AccessTools.Method(typeof(Building_TowerExit), "Leave");
        internal static readonly FieldInfo PendingLeaver = AccessTools.Field(typeof(Building_TowerExit), "pendingLeaver");
        public static void OrderDown(Building_MultiFloorStair stair, Pawn pawn)
        {
            if (stair != null && pawn != null && stair.Spawned && pawn.Map == stair.Map && stair.DescendAvailable)
                stair.OrderDescend(pawn);
        }
        public static void Down(Building_MultiFloorStair stair)
        {
            if (stair != null && stair.Spawned && stair.DescendAvailable) stair.Descend();
        }
        public static void RetireEmpty(Building_TowerExit exit)
        {
            var map = exit?.Map;
            if (map != null && !map.mapPawns.FreeColonistsSpawned.Any(p => !p.Downed))
                TowerFloors.Retire(map, null);
        }
        public static void OrderLeave(Building_TowerExit exit, Pawn pawn)
        {
            if (exit == null || pawn?.jobs == null || !exit.Spawned || pawn.Map != exit.Map) return;
            var job = JobMaker.MakeJob(JobDefOf.Goto, exit);
            job.playerForced = true;
            pawn.jobs.TryTakeOrderedJob(job, JobTag.Misc);
            PendingLeaver.SetValue(exit, pawn);
        }
    }
    [HarmonyPatch(typeof(Building_MultiFloorStair), nameof(Building_MultiFloorStair.OrderDescend))]
    static class OrderPatch
    {
        static bool Prefix(Building_MultiFloorStair __instance, Pawn pawn)
        {
            if (!MP.InInterface) return true;
            Commands.OrderDown(__instance, pawn);
            return false;
        }
    }
    [HarmonyPatch(typeof(Building_MultiFloorStair), nameof(Building_MultiFloorStair.Descend))]
    static class DownPatch
    {
        static bool Prefix(Building_MultiFloorStair __instance)
        {
            if (!MP.InInterface) return true;
            Commands.Down(__instance);
            return false;
        }
    }
    [HarmonyPatch]
    static class LeavePatch
    {
        static MethodBase TargetMethod() => Commands.LeaveMethod;
        static bool Prefix(Building_TowerExit __instance)
        {
            var map = __instance.Map;
            if (!MP.InInterface || map == null || map.mapPawns.FreeColonistsSpawned.Any(p => !p.Downed)) return true;
            Commands.RetireEmpty(__instance);
            return false;
        }
    }
    [HarmonyPatch(typeof(Building_TowerExit), nameof(Building_TowerExit.GetFloatMenuOptions))]
    static class ExitMenuPatch
    {
        static IEnumerable<FloatMenuOption> Postfix(IEnumerable<FloatMenuOption> __result, Building_TowerExit __instance, Pawn selPawn)
        {
            foreach (var option in __result)
            {
                if (MP.InInterface && option != null && option.action != null &&
                    option.action.Method.DeclaringType != null &&
                    (option.action.Method.DeclaringType == typeof(Building_TowerExit) || option.action.Method.DeclaringType.DeclaringType == typeof(Building_TowerExit)) &&
                    option.action.Target != null)
                {
                    var copy = option;
                    copy.action = () => Commands.OrderLeave(__instance, selPawn);
                }
                yield return option;
            }
        }
    }
}

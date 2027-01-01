using System.Reflection;
using HarmonyLib;
using Multiplayer.API;
using Verse;
using GuildFactionAddon;

namespace IsekaiMP.Guild
{
    [StaticConstructorOnStartup]
    public static class Bootstrap
    {
        static Bootstrap()
        {
            if (!MP.enabled) return;
            foreach (var m in typeof(Commands).GetMethods(BindingFlags.Public | BindingFlags.Static))
                MP.RegisterSyncMethod(m);
            new Harmony("sato.isekai.mp.guild").PatchAll(typeof(Bootstrap).Assembly);
        }
    }
    public static class Commands
    {
        internal static readonly MethodInfo AcceptMethod = AccessTools.Method(typeof(Dialog_GuildQuestBoard), "AcceptEntry");
        public static void Refresh(bool force) => GuildQuestBoardWorldComponent.Get()?.TryRefresh(force);
        public static void Accept(int day, int index, string kind, int rank, bool bounty)
        {
            var board = GuildQuestBoardWorldComponent.Get();
            if (board == null || board.CurrentDay != day || index < 0 || index >= board.Entries.Count) return;
            var entry = board.Entries[index];
            if (entry == null || entry.pawnKindDefName != kind || (int)entry.rank != rank || entry.isBounty != bounty) return;
            AcceptMethod.Invoke(null, new object[] { entry });
        }
    }
    [HarmonyPatch(typeof(GuildQuestBoardWorldComponent), nameof(GuildQuestBoardWorldComponent.TryRefresh))]
    static class RefreshPatch
    {
        static bool Prefix(GuildQuestBoardWorldComponent __instance, bool force, ref bool __result)
        {
            if (!MP.InInterface) return true;
            if (force || Traverse.Create(__instance).Field("lastRefreshDay").GetValue<int>() != __instance.CurrentDay)
                Commands.Refresh(force);
            __result = false;
            return false;
        }
    }
    [HarmonyPatch]
    static class AcceptPatch
    {
        static MethodBase TargetMethod() => Commands.AcceptMethod;
        static bool Prefix(GuildQuestBoardEntry entry)
        {
            if (!MP.InInterface) return true;
            var board = GuildQuestBoardWorldComponent.Get();
            if (board == null || entry == null) return false;
            int index = board.Entries.IndexOf(entry);
            if (index >= 0) Commands.Accept(board.CurrentDay, index, entry.pawnKindDefName, (int)entry.rank, entry.isBounty);
            return false;
        }
    }
}

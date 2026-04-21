using HarmonyLib;

namespace PushBlast.Patches;

[HarmonyPatch(typeof(Player), "Update")]
internal static class LocalPlayerUpdatePatch
{
    private static void Postfix(Player __instance)
    {
        if (__instance == null || !__instance.IsLocal)
        {
            return;
        }

        Runtime.PushBlastRuntime.Tick(__instance);
    }
}

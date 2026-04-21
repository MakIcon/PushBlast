using HarmonyLib;
using UnityEngine;

namespace PushBlast;

[ContentWarningPlugin("PushBlast", "1.0.1", true)]
public sealed class Plugin
{
    private readonly Harmony _harmony;

    public Plugin()
    {
        _harmony = new Harmony("PushBlast");
        Runtime.PushBlastRuntime.Initialize();
        _harmony.PatchAll();
        Debug.Log("[PushBlast] Plugin loaded.");
    }
}

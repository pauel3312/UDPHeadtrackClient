using System;
using BepInEx;
using BepInEx.Logging;
using HarmonyLib;
using JetBrains.Annotations;

namespace UHTC;

/// <inheritdoc />
[BepInPlugin(PluginInfo.PLUGIN_GUID, PluginInfo.PLUGIN_NAME, PluginInfo.PLUGIN_VERSION)]
public class Plugin : BaseUnityPlugin
{
    internal static Plugin Instance { get; private set; } = null!;
    
    internal static ManualLogSource Log { get; private set; } = null!;

    private static Harmony? Harmony { get; set; }
    private static bool IsPatched { get; set; }

    private void Awake()
    {
        Instance = this;
        Log = Logger;
        PatchAll();
    }
    
    private static void PatchAll()
    {
        if (IsPatched)
        {
            Log.LogWarning("Already patched!");
            return;
        }
        
        Log.LogDebug("Patching...");
        
        Harmony ??= new Harmony(PluginInfo.PLUGIN_GUID);
        
        try
        {
            Harmony.PatchAll();
            IsPatched = true;
            Log.LogDebug("Patched!");
        }
        catch (Exception e)
        {
            Log.LogError($"Aborting server launch: Failed to Harmony patch the game. Error trace:\n{e}");
        }
    }
    
    [UsedImplicitly]
    private void UnpatchSelf()
    {
        if (Harmony == null)
        {
            Log.LogError("Harmony instance is null!");
            return;
        }
        
        if (!IsPatched)
        {
            Log.LogWarning("Already unpatched!");
            return;
        }
        
        Log.LogDebug("Unpatching...");
        
        Harmony.UnpatchSelf();
        IsPatched = false;
        
        Log.LogDebug("Unpatched!");
    }

}
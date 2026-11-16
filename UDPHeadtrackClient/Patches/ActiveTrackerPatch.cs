using System;
using HarmonyLib;

namespace UHTC.Patches;

/// <summary>
///     Prefix patch for HeadTrackerManager.ActiveTracker getter
/// </summary>
[HarmonyPatch(typeof(HeadTrackerManager))]
public class ActiveTrackerPatch
{
    /// <summary>
    ///     Prefix for the ActiveTracker property getter
    /// </summary>
    /// <param name="__result">The output value of the original method</param>
    /// <returns>False to skip the original method, true to continue</returns>
    [HarmonyPatch(nameof(HeadTrackerManager.ActiveTracker), MethodType.Getter)]
    [HarmonyPrefix]
    // ReSharper disable once InconsistentNaming
    public static bool Prefix(ref IHeadTracker __result)
    {
        if ((int)PlayerSettings.headTrackerType != Enum.GetNames(typeof(HeadTrackerType)).Length) return true;
        __result = UDPHeadTracker.Instance;
        return false;
    }
}

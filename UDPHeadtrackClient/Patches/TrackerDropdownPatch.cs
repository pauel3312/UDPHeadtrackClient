using HarmonyLib;

namespace UHTC.Patches;

/// <summary>
///     Patch for the headtracker dropdown
/// </summary>
[HarmonyPatch(typeof(HeadTrackerDropDown))]
public class TrackerDropdownPatch
{
    /// <summary>
    ///     Add UDP option to the dropdown
    /// </summary>
    /// <param name="__instance"></param>
    [HarmonyPatch(nameof(HeadTrackerDropDown.PopulateDropdown))]
    [HarmonyPostfix]
    public static void PopulateDropdownPostfix(HeadTrackerDropDown __instance)
    {
        __instance.selectedHeadTrackerDropDown.AddOptions(["Opentrack UDP"]);
    }
}
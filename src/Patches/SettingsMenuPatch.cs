using System;
using HarmonyLib;

namespace SliderSens.Patches
{
    // Each settings menu gets the arrow-key handler in Start. The game sets the sliders up later,
    // in a coroutine that waits for the saved settings; the handler looks them up only when a key
    // is pressed, so the order doesn't matter.
    [HarmonyPatch(typeof(SettingsMenu), "Start")]
    internal static class SettingsMenuPatch
    {
        private static void Postfix(SettingsMenu __instance)
        {
            try
            {
                KeyboardFineAdjust.AddTo(__instance);
            }
            catch (Exception e)
            {
                KeyboardFineAdjust.Fail("Arrow keys: adding them to the settings menu", e);
            }
        }
    }
}

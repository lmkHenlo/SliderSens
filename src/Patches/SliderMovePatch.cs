using System;
using HarmonyLib;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace SliderSens.Patches
{
    // Unity's own Left/Right on a selected slider (Slider.OnMove: 10% of the slider, or a move to
    // the control at its side) is held back so one press never moves two things:
    // - on every slider while an arrow key belongs to a sensitivity slider;
    // - on a sensitivity slider while the gamepad steps it.
    // Up and Down, and Left and Right at any other time, go through untouched.
    [HarmonyPatch(typeof(Slider), nameof(Slider.OnMove))]
    internal static class SliderMovePatch
    {
        private static bool Prefix(Slider __instance, AxisEventData __0)
        {
            if (__0 == null || (__0.moveDir != MoveDirection.Left && __0.moveDir != MoveDirection.Right))
                return true;
            try
            {
                return !(KeyboardFineAdjust.OwnsArrowKeys() || GamepadFineAdjust.Owns(__instance));
            }
            catch (Exception e)
            {
                // Fail open: Unity moves the slider as usual, and the arrow keys (the part that
                // threw) turn off so they can't move it a second time.
                KeyboardFineAdjust.Fail("Arrow keys: Unity's own slider step held back", e);
                return true;
            }
        }
    }
}

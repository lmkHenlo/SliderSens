using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace SliderSens
{
    /// <summary>
    /// The arrow keys on a settings menu's sensitivity sliders: Left and Right step the slider
    /// under the mouse pointer (or, failing that, the selected one, usually the one last clicked)
    /// by 0.01, or 0.1 with Shift. Added to each settings menu, so it only runs while the menu is open.
    /// </summary>
    internal sealed class KeyboardFineAdjust : MonoBehaviour
    {
        /// <summary>
        /// Set by the plugin once the patches this needs are in and Keyboard.FineAdjust is on. It
        /// turns false again if the mod stops after an error.
        /// </summary>
        internal static Func<bool> IsOn = () => false;

        private static readonly List<KeyboardFineAdjust> _open = new List<KeyboardFineAdjust>();
        private static bool _failed;

        private SettingsMenu _menu;
        private HoldRepeat _repeat;

        /// <summary>
        /// Adds the handler to <paramref name="menu"/>. The menu's sliders may not be set up yet (the
        /// game does that in a coroutine); they're looked up when a key is pressed, so that's fine.
        /// </summary>
        internal static void AddTo(SettingsMenu menu)
        {
            if (menu == null || menu.GetComponent<KeyboardFineAdjust>() != null) return;
            menu.gameObject.AddComponent<KeyboardFineAdjust>()._menu = menu;
        }

        /// <summary>Turns the arrow keys off for the rest of the session, with one log line.</summary>
        internal static void Fail(string where, Exception e)
        {
            if (_failed) return;
            _failed = true;
            Plugin.Log.LogError($"Arrow keys are off for this session after an error in \"{where}\": {e}");
        }

        private void OnEnable() => _open.Add(this);

        private void OnDisable()
        {
            _open.Remove(this);
            _repeat.Reset();
        }

        private void Update()
        {
            if (_failed || !IsOn())
                return;
            try
            {
                Keyboard keyboard = Keyboard.current;
                int direction = keyboard != null && InputManager.UsingKeyboard ? Direction(keyboard) : 0;
                // Looked up only while an arrow key is held, not every frame the menu is open.
                SensitivitySlider target = direction != 0 ? Target() : null;
                if (target == null)
                {
                    _repeat.Reset();
                    return;
                }
                if (!_repeat.Tick(direction, Time.unscaledDeltaTime))
                    return;
                float step = keyboard.shiftKey.isPressed ? Sensitivity.CoarseStep : Sensitivity.FineStep;
                SensitivitySliders.Step(target, direction * step, target.SnapOnKeyboard);
            }
            catch (Exception e)
            {
                Fail("Arrow keys: fine adjustment", e);
            }
        }

        /// <summary>
        /// True while the arrow keys belong to a sensitivity slider. Unity's own arrow-key step
        /// (10% of the slider) is held back then, on every slider, so one key press never
        /// moves two things.
        /// </summary>
        internal static bool OwnsArrowKeys()
        {
            if (_failed || !IsOn() || !InputManager.UsingKeyboard) return false;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null || !(keyboard.leftArrowKey.isPressed || keyboard.rightArrowKey.isPressed)) return false;
            foreach (KeyboardFineAdjust menu in _open)
            {
                if (menu.Target() != null)
                    return true;
            }
            return false;
        }

        /// <summary>1 for Right, -1 for Left, 0 for neither or both.</summary>
        private static int Direction(Keyboard keyboard) =>
            (keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed ? 1 : 0);

        /// <summary>The sensitivity slider under the mouse pointer, else the selected one, else null.</summary>
        private SensitivitySlider Target()
        {
            if (_menu == null) return null;

            GameObject selected = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
            if (selected != null)
            {
                // Typing in a text box: the arrow keys move the text cursor, nothing else.
                TMP_InputField input = selected.GetComponent<TMP_InputField>();
                if (input != null && input.isFocused) return null;
            }

            Mouse mouse = Mouse.current;
            if (mouse != null)
            {
                Vector2 pointer = mouse.position.ReadValue();
                foreach (SliderOption option in MenuSliders())
                {
                    SensitivitySlider s = Usable(option);
                    if (s != null && IsUnder(s.Slider, pointer))
                        return s;
                }
            }

            if (selected != null)
            {
                Slider slider = selected.GetComponent<Slider>();
                foreach (SliderOption option in MenuSliders())
                {
                    SensitivitySlider s = Usable(option);
                    if (s != null && ReferenceEquals(s.Slider, slider))
                        return s;
                }
            }
            return null;
        }

        private IEnumerable<SliderOption> MenuSliders()
        {
            yield return _menu.mouseSensitivity;
            yield return _menu.mouseAimSensitivity;
            yield return _menu.controllerSensitivity;
            yield return _menu.controllerAimSensitivity;
        }

        private static SensitivitySlider Usable(SliderOption option)
        {
            SensitivitySlider s = SensitivitySliders.Find(option);
            if (s == null) return null;
            Slider slider = s.Slider;
            return slider != null && slider.IsActive() && slider.IsInteractable() ? s : null;
        }

        private static bool IsUnder(Slider slider, Vector2 pointer)
        {
            RectTransform rect = slider.transform as RectTransform;
            if (rect == null) return false;
            Canvas canvas = slider.GetComponentInParent<Canvas>();
            if (canvas != null) canvas = canvas.rootCanvas;
            Camera camera = canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
            return RectTransformUtility.RectangleContainsScreenPoint(rect, pointer, camera);
        }
    }
}

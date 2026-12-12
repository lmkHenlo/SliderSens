using System;
using System.Collections.Generic;

namespace SliderSens
{
    /// <summary>
    /// The sensitivity numbers: the 0.01 grid, the game's own slider curve and a copy of its snap
    /// to 1.0x. Only maths on floats, so every case can be checked without the game running.
    /// </summary>
    internal static class Sensitivity
    {
        // The grid. StepsPerUnit and LabelFormat change together: 100 steps, two decimal places.

        /// <summary>Grid steps per 1.0x.</summary>
        internal const int StepsPerUnit = 100;

        /// <summary>The label, as the game's own <c>"{0:0.0}x"</c> with one more place.</summary>
        internal const string LabelFormat = "{0:0.00}x";

        /// <summary>The finest step, one grid step: 0.01x. Left/Right on the keyboard and gamepad.</summary>
        internal const float FineStep = 1f / StepsPerUnit;

        /// <summary>The coarse step: 0.1x. Shift on the keyboard, either trigger on the gamepad.</summary>
        internal const float CoarseStep = 0.1f;

        /// <summary>The value at the middle of every sensitivity slider (the game's own "middle" argument).</summary>
        internal const float Middle = 1f;

        /// <summary>
        /// Where the game snaps a slider to, and how close it must be: half way, from 0.45 to 0.55
        /// of the slider. Copies of the literals in <c>SliderOption.SetSensitivityValue</c> and
        /// <c>SnapToMiddle</c>, which can't be called with other arguments; check them after a game update.
        /// </summary>
        internal const float SnapPosition = 0.5f;
        internal const float SnapTolerance = 0.05f;

        /// <summary>
        /// A loaded value this close to the 0.01 grid was set on it. The slider's round trip moves a
        /// value by about a millionth, so anything further away was set some other way and is kept.
        /// </summary>
        internal const float GridTolerance = 5e-5f;

        /// <summary>The game's slider position (0-1) to sensitivity: <c>SliderOption.RemapSliderValueToValueMiddleLinear</c>.</summary>
        internal static Func<float, float, float, float, float> ToValue;

        /// <summary>The game's sensitivity to slider position: <c>SliderOption.RemapValueSliderValueMiddleLinear</c>.</summary>
        internal static Func<float, float, float, float, float> ToPosition;

        // The snap zone's edges for each (min, max): the nearest grid values the game doesn't snap.
        private static readonly Dictionary<long, float[]> _edges = new Dictionary<long, float[]>();

        /// <summary>The nearest value on the 0.01 grid, kept between <paramref name="min"/> and <paramref name="max"/>.</summary>
        internal static float Round(float value, float min, float max)
        {
            if (float.IsNaN(value))
                value = Middle;
            double steps = Math.Round((double)value * StepsPerUnit, MidpointRounding.AwayFromZero);
            // Both sides are whole numbers a float holds exactly, so the division gives the float
            // nearest to the decimal (1.23f for 123 / 100).
            float rounded = (float)steps / StepsPerUnit;
            if (rounded < min) return min;
            if (rounded > max) return max;
            return rounded;
        }

        /// <summary>
        /// A saved value as the settings menu loads it: put back on the grid if it was set on it,
        /// otherwise left exactly as the game reads it (a value dragged without the mod, or typed in).
        /// </summary>
        internal static float FromLoaded(float value, float min, float max)
        {
            float rounded = Round(value, min, max);
            return Math.Abs(value - rounded) <= GridTolerance ? rounded : value;
        }

        /// <summary>The slider position the game shows <paramref name="value"/> at.</summary>
        internal static float Position(float value, float min, float max) => ToPosition(value, min, max, Middle);

        /// <summary>The sensitivity the game reads from slider position <paramref name="position"/>.</summary>
        internal static float Value(float position, float min, float max) => ToValue(position, min, max, Middle);

        /// <summary>True if the game's mouse-and-keyboard snap would turn <paramref name="value"/> into 1.0x.</summary>
        internal static bool InSnapZone(float value, float min, float max) =>
            Snaps(Position(value, min, max));

        /// <summary>
        /// The game's snap test (<c>SliderOption.Snap</c>), mirrored: the same call to
        /// <c>FloatExtensions.Approximately</c> with the game's middle and tolerance.
        /// </summary>
        internal static bool Snaps(float position) =>
            FloatExtensions.Approximately(position, SnapPosition, SnapTolerance);

        /// <summary>
        /// The value one fine-adjust step from <paramref name="current"/>. With <paramref name="snaps"/>
        /// (the game's mouse-and-keyboard snap), the snap zone around 1.0x counts as a single step:
        /// stepping into it lands on 1.00x, stepping on from 1.00x lands on the zone's far edge.
        /// Without it, every value on the grid can be reached.
        /// </summary>
        internal static float Step(float current, float delta, float min, float max, bool snaps)
        {
            float from = Round(current, min, max);
            float target = Round(current + delta, min, max);
            if (!snaps || target == Middle || !InSnapZone(target, min, max))
                return target;

            float[] edges = SnapZoneEdges(min, max);
            if (delta > 0f)
                return from < Middle ? Middle : edges[1];
            return from > Middle ? Middle : edges[0];
        }

        /// <summary>
        /// The largest grid value below 1.0x and the smallest above it that the game doesn't snap,
        /// worked out with the game's own conversion and the mirrored test.
        /// </summary>
        internal static float[] SnapZoneEdges(float min, float max)
        {
            long key = ((long)Math.Round(min * StepsPerUnit) << 32) | (uint)Math.Round(max * StepsPerUnit);
            if (_edges.TryGetValue(key, out float[] edges))
                return edges;

            int middle = (int)Math.Round(Middle * StepsPerUnit);
            int lowest = (int)Math.Round(min * StepsPerUnit);
            int highest = (int)Math.Round(max * StepsPerUnit);
            float below = min, above = max;
            for (int k = middle - 1; k >= lowest; k--)
            {
                float v = (float)k / StepsPerUnit;
                if (!InSnapZone(v, min, max))
                {
                    below = v;
                    break;
                }
            }
            for (int k = middle + 1; k <= highest; k++)
            {
                float v = (float)k / StepsPerUnit;
                if (!InSnapZone(v, min, max))
                {
                    above = v;
                    break;
                }
            }
            edges = new[] { below, above };
            _edges[key] = edges;
            return edges;
        }
    }
}

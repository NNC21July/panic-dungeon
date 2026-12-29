using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEditor;
using UnityEngine;

namespace TweenBaker
{
    internal enum IntermediateHandling { PreserveAndSkip, Replace, EaseEachSegment }

    internal sealed class BakeTarget
    {
        internal EditorCurveBinding Binding;
        internal List<int> KeyIndices = new List<int>();
    }

    internal sealed class BakeOptions
    {
        internal Ease Ease = Ease.OutBounce;
        internal int Subdivisions = 16;
        internal float Amplitude = 1.70158f;
        internal float Period;
        internal float BounceIntensity = 1f;
        internal IntermediateHandling Intermediate = IntermediateHandling.PreserveAndSkip;
    }

    internal static class CurveBaker
    {
        internal static bool IsSupported(EditorCurveBinding binding)
        {
            // Quaternion components must be handled as a rotation, not four unrelated floats.
            return !binding.isPPtrCurve && !binding.isDiscreteCurve &&
                   !(binding.type == typeof(Transform) && binding.propertyName.StartsWith("m_LocalRotation.", StringComparison.Ordinal));
        }

        internal static string ValidateClip(AnimationClip clip)
        {
            if (clip == null) return "Choose an animation clip.";
            if (EditorApplication.isPlayingOrWillChangePlaymode) return "Exit Play mode before baking.";
            string path = AssetDatabase.GetAssetPath(clip);
            if (string.IsNullOrEmpty(path) || !path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase) ||
                !path.EndsWith(".anim", StringComparison.OrdinalIgnoreCase) || !AssetDatabase.IsMainAsset(clip))
                return "Choose a standalone, editable .anim asset in Assets. Imported model clips are read-only.";
            if (!AssetDatabase.IsOpenForEdit(clip)) return "The animation clip is read-only or locked by version control.";
            foreach (AnimationWindow window in Resources.FindObjectsOfTypeAll<AnimationWindow>())
                if (window.recording) return "Stop recording in the Animation window before baking.";
            return null;
        }

        internal static AnimationCurve BakeCurve(AnimationCurve original, IList<int> selected, BakeOptions options, out int generated, out int segments)
        {
            generated = 0;
            segments = 0;
            if (original == null || selected == null || selected.Count < 2) throw new ArgumentException("Select at least two keys per property.");
            if (options.Subdivisions < 2 || options.Subdivisions > 256) throw new ArgumentException("Subdivisions must be between 2 and 256.");
            if (float.IsNaN(options.Amplitude) || float.IsInfinity(options.Amplitude) || float.IsNaN(options.Period) || float.IsInfinity(options.Period) || options.Amplitude < 0 || options.Period < 0)
                throw new ArgumentException("Easing parameters must be finite non-negative values.");
            if (float.IsNaN(options.BounceIntensity) || float.IsInfinity(options.BounceIntensity) || options.BounceIntensity < 0 || options.BounceIntensity > 2)
                throw new ArgumentException("Bounce intensity must be between 0 and 2.");
            Keyframe[] source = original.keys;
            int[] indices = selected.Distinct().OrderBy(i => i).ToArray();
            if (indices.Length < 2 || indices[0] < 0 || indices[indices.Length - 1] >= source.Length) throw new ArgumentException("The selected keys are no longer valid. Refresh the selection.");

            var intervals = new List<Tuple<int, int>>();
            for (int n = 0; n < indices.Length - 1; n++)
            {
                int a = indices[n], b = indices[n + 1];
                if (b - a > 1 && options.Intermediate == IntermediateHandling.PreserveAndSkip)
                    throw new ArgumentException("There are unselected keys between selected endpoints. Select consecutive keys, choose 'Ease Each Segment', or explicitly replace them.");
                if (options.Intermediate == IntermediateHandling.EaseEachSegment)
                    for (int i = a; i < b; i++) intervals.Add(Tuple.Create(i, i + 1));
                else intervals.Add(Tuple.Create(a, b));
            }
            var replacements = new Dictionary<int, List<Keyframe>>();
            var changedLeft = new HashSet<float>();
            var changedRight = new HashSet<float>();
            foreach (var pair in intervals)
            {
                Keyframe a = source[pair.Item1], b = source[pair.Item2];
                float duration = b.time - a.time;
                if (!(duration > 0) || float.IsInfinity(duration)) throw new ArgumentException("Key times must form a finite, positive interval.");
                var samples = new SortedSet<float>();
                for (int i = 1; i < options.Subdivisions; i++) samples.Add((float)i / options.Subdivisions);
                // Bounce has sharp direction changes; include the exact DOTween impact times.
                AddBounceCorners(samples, options.Ease);
                var keys = new List<Keyframe>();
                foreach (float t in samples)
                {
                    float time = Mathf.LerpUnclamped(a.time, b.time, t);
                    if (time <= a.time || time >= b.time || (keys.Count > 0 && time <= keys[keys.Count - 1].time)) continue;
                    float value = Mathf.LerpUnclamped(a.value, b.value, EasingEvaluator.Evaluate(options.Ease, t, options.Amplitude, options.Period, options.BounceIntensity));
                    if (float.IsNaN(value) || float.IsInfinity(value)) throw new ArgumentException("Easing produced a non-finite value. Check its parameters.");
                    keys.Add(new Keyframe(time, value));
                }
                replacements.Add(pair.Item1, keys);
                changedRight.Add(a.time);
                changedLeft.Add(b.time);
                generated += keys.Count;
                segments++;
            }
            var resultKeys = new List<Keyframe>();
            var retainedTimes = new HashSet<float>();
            for (int i = 0; i < source.Length; i++)
            {
                bool removed = intervals.Any(pair => i > pair.Item1 && i < pair.Item2);
                if (removed) continue;
                resultKeys.Add(source[i]);
                retainedTimes.Add(source[i].time);
                if (replacements.TryGetValue(i, out var inserted)) resultKeys.AddRange(inserted);
            }
            var result = new AnimationCurve(resultKeys.ToArray()) { preWrapMode = original.preWrapMode, postWrapMode = original.postWrapMode };
            // Piecewise-linear tangents reproduce samples without introducing accidental overshoots.
            // Touch only the inside handles of segment endpoints; the outside handles remain intact.
            var all = result.keys;
            for (int i = 0; i < all.Length; i++)
            {
                bool generatedKey = !retainedTimes.Contains(all[i].time);
                bool left = generatedKey || changedLeft.Contains(all[i].time);
                bool right = generatedKey || changedRight.Contains(all[i].time);
                if (!left && !right) continue;
                Keyframe key = all[i];
                AnimationUtility.SetKeyBroken(result, i, true);
                if (left) AnimationUtility.SetKeyLeftTangentMode(result, i, AnimationUtility.TangentMode.Free);
                if (right) AnimationUtility.SetKeyRightTangentMode(result, i, AnimationUtility.TangentMode.Free);
                Keyframe edited = result.keys[i];
                if (left) { edited.inTangent = (all[i].value - all[i - 1].value) / (all[i].time - all[i - 1].time); edited.weightedMode &= ~WeightedMode.In; }
                else { edited.inTangent = key.inTangent; edited.inWeight = key.inWeight; }
                if (right) { edited.outTangent = (all[i + 1].value - all[i].value) / (all[i + 1].time - all[i].time); edited.weightedMode &= ~WeightedMode.Out; }
                else { edited.outTangent = key.outTangent; edited.outWeight = key.outWeight; }
                result.MoveKey(i, edited);
            }
            return result;
        }

        private static void AddBounceCorners(SortedSet<float> samples, Ease ease)
        {
            float[] corners = { 1f / 2.75f, 2f / 2.75f, 2.5f / 2.75f };
            foreach (float corner in corners)
            {
                if (ease == Ease.OutBounce) samples.Add(corner);
                if (ease == Ease.InBounce) samples.Add(1f - corner);
                if (ease == Ease.InOutBounce) { samples.Add((1f - corner) * .5f); samples.Add((1f + corner) * .5f); }
            }
        }
    }
}

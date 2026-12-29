using System;
using System.Collections.Generic;
using DG.Tweening;
using UnityEditor;
using UnityEngine;

namespace TweenBaker
{
    // Run from the Editor without altering any project animation assets.
    internal static class TweenBakerChecks
    {
        [MenuItem("Window/Animation/Run Tween Baker Core Checks")]
        private static void Run()
        {
            int passed = 0;
            try
            {
                Check(Ease.Linear, 0, 1, .001f); passed++;
                Check(Ease.OutBounce, 1.7f, 1, .025f); passed++;
                Check(Ease.OutElastic, -1, 2, .08f); passed++;
                Check(Ease.OutBack, 1, 0, .01f); passed++;
                Check(Ease.InOutCubic, -3, -7, .02f); passed++;
                Check(Ease.OutBounce, 2, 2, .001f); passed++;
                var options = new BakeOptions { Subdivisions = 16, Ease = Ease.Linear };
                var original = new AnimationCurve(new Keyframe(-1, -5), new Keyframe(0, 0), new Keyframe(.000001f, 1), new Keyframe(1, 4));
                var baked = CurveBaker.BakeCurve(original, new List<int> { 1, 2 }, options, out _, out _);
                Assert(baked.keys[0].time == -1 && baked.keys[baked.length - 1].value == 4, "Outside keys changed");
                for (int i = 1; i < baked.length; i++) Assert(baked.keys[i].time > baked.keys[i - 1].time, "Duplicate times");
                passed++;
                var triple = new AnimationCurve(new Keyframe(0, 0), new Keyframe(1, 2), new Keyframe(2, 1));
                bool rejected = false;
                try { CurveBaker.BakeCurve(triple, new List<int> { 0, 2 }, options, out _, out _); } catch (ArgumentException) { rejected = true; }
                Assert(rejected, "Intermediate key was not protected");
                options.Intermediate = IntermediateHandling.EaseEachSegment;
                baked = CurveBaker.BakeCurve(triple, new List<int> { 0, 2 }, options, out _, out int segments);
                Assert(segments == 2 && Mathf.Abs(baked.Evaluate(1) - 2) < .0001f, "Middle key was not preserved");
                passed++;
                options.Intermediate = IntermediateHandling.Replace;
                baked = CurveBaker.BakeCurve(triple, new List<int> { 0, 2 }, options, out _, out segments);
                Assert(segments == 1 && Mathf.Abs(baked.Evaluate(1) - .5f) < .001f, "Replacement did not cover the entire interval");
                passed++;
                Assert(CurveBaker.ValidateClip(null) != null, "Missing clip accepted");
                Assert(!CurveBaker.IsSupported(EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalRotation.x")), "Quaternion curve accepted");
                passed++;
                Debug.Log($"Tween Baker: {passed} core checks passed. These do not cover Undo or the Animation window UI.");
                EditorUtility.DisplayDialog("Tween Baker", $"{passed} core checks passed. See Console for maximum approximation errors. Test Undo and the UI separately.", "OK");
            }
            catch (Exception error)
            {
                Debug.LogException(error);
                EditorUtility.DisplayDialog("Tween Baker checks failed", $"Passed {passed} checks before failure. See Console.\n\n{error.Message}", "OK");
            }
        }

        private static void Check(Ease ease, float start, float end, float tolerance)
        {
            var original = new AnimationCurve(new Keyframe(0, start), new Keyframe(.44f, end));
            var options = new BakeOptions { Subdivisions = 32, Ease = ease };
            var baked = CurveBaker.BakeCurve(original, new List<int> { 0, 1 }, options, out _, out _);
            Assert(baked.keys[0].time == 0 && baked.keys[0].value == start && baked.keys[baked.length - 1].time == .44f && baked.keys[baked.length - 1].value == end, "Endpoints changed");
            float maxError = 0;
            for (int i = 0; i <= 1024; i++)
            {
                float t = (i + .37f) / 1025f;
                float expected = Mathf.LerpUnclamped(start, end, EasingEvaluator.Evaluate(ease, t, options.Amplitude, options.Period));
                maxError = Mathf.Max(maxError, Mathf.Abs(expected - baked.Evaluate(t * .44f)));
            }
            Debug.Log($"Tween Baker {ease}: maximum between-key error {maxError:0.######} (32 subdivisions)");
            Assert(maxError <= tolerance, $"{ease} error {maxError} exceeds {tolerance}");
        }

        private static void Assert(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}

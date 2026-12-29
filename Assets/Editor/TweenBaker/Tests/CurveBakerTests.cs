using System;
using System.Collections.Generic;
using DG.Tweening;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace TweenBaker.Tests
{
    public sealed class CurveBakerTests
    {
        [TestCase(Ease.OutBounce, .55f)]
        [TestCase(Ease.InBounce, .45f)]
        [TestCase(Ease.InOutBounce, .225f)]
        [TestCase(Ease.InOutBounce, .775f)]
        public void BounceIntensityChangesReboundsButPreservesEndpoints(Ease ease, float t)
        {
            float baseline = t < .5f && ease != Ease.OutBounce ? 0f : 1f;
            float normal = EasingEvaluator.Evaluate(ease, t, 1.70158f, 0f, 1f);
            float gentle = EasingEvaluator.Evaluate(ease, t, 1.70158f, 0f, .5f);
            float strong = EasingEvaluator.Evaluate(ease, t, 1.70158f, 0f, 2f);
            Assert.That(Mathf.Abs(gentle - baseline), Is.EqualTo(Mathf.Abs(normal - baseline) * .5f).Within(.0001f));
            Assert.That(Mathf.Abs(strong - baseline), Is.EqualTo(Mathf.Abs(normal - baseline) * 2f).Within(.0001f));
            Assert.That(EasingEvaluator.Evaluate(ease, 0, 1.70158f, 0, 2), Is.EqualTo(0).Within(.0001f));
            Assert.That(EasingEvaluator.Evaluate(ease, 1, 1.70158f, 0, 2), Is.EqualTo(1).Within(.0001f));

            var options = new BakeOptions { Ease = ease, BounceIntensity = 2, Subdivisions = 64 };
            var input = new AnimationCurve(new Keyframe(0, 1.7f), new Keyframe(1, 1f));
            var baked = CurveBaker.BakeCurve(input, new List<int> { 0, 1 }, options, out _, out _);
            Assert.That(baked.Evaluate(t), Is.EqualTo(Mathf.LerpUnclamped(1.7f, 1f, strong)).Within(.01f));
            Assert.That(baked.keys[0].value, Is.EqualTo(1.7f));
            Assert.That(baked.keys[baked.length - 1].value, Is.EqualTo(1f));
        }

        [TestCase(Ease.Linear, 0f, 1f, .001f)]
        [TestCase(Ease.OutBounce, 1.7f, 1f, .025f)]
        [TestCase(Ease.OutElastic, -1f, 2f, .08f)]
        [TestCase(Ease.OutBack, 1f, 0f, .01f)]
        [TestCase(Ease.InOutCubic, -3f, -7f, .02f)]
        [TestCase(Ease.OutBounce, 2f, 2f, .001f)]
        public void SamplesMatchDOTweenBetweenKeys(Ease ease, float start, float end, float tolerance)
        {
            var options = new BakeOptions { Ease = ease, Subdivisions = 32 };
            var input = new AnimationCurve(new Keyframe(0, start), new Keyframe(.44f, end));
            var output = CurveBaker.BakeCurve(input, new List<int> { 0, 1 }, options, out _, out _);
            Assert.That(output.keys[0].value, Is.EqualTo(start));
            Assert.That(output.keys[output.length - 1].time, Is.EqualTo(.44f));
            Assert.That(output.keys[output.length - 1].value, Is.EqualTo(end));
            float error = 0;
            for (int i = 0; i < 1024; i++)
            {
                float t = (i + .37f) / 1024f;
                float expected = Mathf.LerpUnclamped(start, end, EasingEvaluator.Evaluate(ease, t, options.Amplitude, options.Period));
                error = Mathf.Max(error, Mathf.Abs(expected - output.Evaluate(t * .44f)));
            }
            TestContext.WriteLine($"{ease} maximum error: {error}");
            Assert.That(error, Is.LessThanOrEqualTo(tolerance));
        }

        [Test]
        public void BounceAndBackRetainTheirDistinctShape()
        {
            var options = new BakeOptions { Ease = Ease.OutBounce, Subdivisions = 32 };
            var input = new AnimationCurve(new Keyframe(0, 1.7f), new Keyframe(.44f, 1));
            var output = CurveBaker.BakeCurve(input, new List<int> { 0, 1 }, options, out _, out _);
            Assert.That(output.Evaluate(.16f), Is.EqualTo(1).Within(.002f));
            Assert.That(output.Evaluate(.24f), Is.EqualTo(1.175f).Within(.004f));
            options.Ease = Ease.OutBack;
            output = CurveBaker.BakeCurve(input, new List<int> { 0, 1 }, options, out _, out _);
            Assert.That(output.Evaluate(.32f), Is.LessThan(1));
            options.Ease = Ease.OutElastic;
            output = CurveBaker.BakeCurve(input, new List<int> { 0, 1 }, options, out _, out _);
            Assert.That(output.Evaluate(.06f), Is.LessThan(1));
        }

        [Test]
        public void PreservesOutsideKeysWrapModesAndVeryShortTimes()
        {
            var input = new AnimationCurve(new Keyframe(-1, -2), new Keyframe(0, 1), new Keyframe(.000001f, 2), new Keyframe(1, 3)) { preWrapMode = WrapMode.Loop, postWrapMode = WrapMode.PingPong };
            var output = CurveBaker.BakeCurve(input, new List<int> { 1, 2 }, new BakeOptions(), out _, out _);
            Assert.That(output.keys[0].value, Is.EqualTo(-2));
            Assert.That(output.keys[output.length - 1].value, Is.EqualTo(3));
            Assert.That(output.preWrapMode, Is.EqualTo(WrapMode.Loop));
            Assert.That(output.postWrapMode, Is.EqualTo(WrapMode.PingPong));
            for (int i = 1; i < output.length; i++) Assert.That(output.keys[i].time, Is.GreaterThan(output.keys[i - 1].time));
        }

        [Test]
        public void IntermediateKeysAreProtectedSplitOrExplicitlyReplaced()
        {
            var input = new AnimationCurve(new Keyframe(0, 0), new Keyframe(1, 2), new Keyframe(2, 1));
            var selected = new List<int> { 0, 2 };
            var options = new BakeOptions { Ease = Ease.Linear };
            Assert.Throws<ArgumentException>(() => CurveBaker.BakeCurve(input, selected, options, out _, out _));
            options.Intermediate = IntermediateHandling.EaseEachSegment;
            var split = CurveBaker.BakeCurve(input, selected, options, out _, out int count);
            Assert.That(count, Is.EqualTo(2)); Assert.That(split.Evaluate(1), Is.EqualTo(2).Within(.001f));
            options.Intermediate = IntermediateHandling.Replace;
            var replaced = CurveBaker.BakeCurve(input, selected, options, out _, out count);
            Assert.That(count, Is.EqualTo(1)); Assert.That(replaced.Evaluate(1), Is.EqualTo(.5f).Within(.001f));
        }

        [Test]
        public void UnsupportedCurvesAndMissingClipAreRejected()
        {
            Assert.That(CurveBaker.ValidateClip(null), Is.Not.Null);
            Assert.That(CurveBaker.IsSupported(EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalRotation.x")), Is.False);
            Assert.That(CurveBaker.IsSupported(EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite")), Is.False);
        }

        [Test]
        public void BatchEditPreservesUnrelatedCurveAndSupportsUndoRedo()
        {
            var clip = new AnimationClip();
            try
            {
                var x = EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalScale.x");
                var y = EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalScale.y");
                var z = EditorCurveBinding.FloatCurve("", typeof(Transform), "m_LocalPosition.x");
                var input = new AnimationCurve(new Keyframe(0, 1.7f), new Keyframe(.44f, 1));
                AnimationUtility.SetEditorCurves(clip, new[] { x, y, z }, new[] { input, input, input });
                Undo.RegisterCompleteObjectUndo(clip, "Tween Baker test");
                var baked = CurveBaker.BakeCurve(input, new List<int> { 0, 1 }, new BakeOptions(), out _, out _);
                AnimationUtility.SetEditorCurves(clip, new[] { x, y }, new[] { baked, baked });
                Assert.That(AnimationUtility.GetEditorCurve(clip, z).length, Is.EqualTo(2));
                Assert.That(AnimationUtility.GetEditorCurve(clip, x).length, Is.GreaterThan(2));
                Undo.FlushUndoRecordObjects(); Undo.PerformUndo();
                Assert.That(AnimationUtility.GetEditorCurve(clip, x).length, Is.EqualTo(2));
                Undo.PerformRedo();
                Assert.That(AnimationUtility.GetEditorCurve(clip, x).length, Is.GreaterThan(2));
            }
            finally { UnityEngine.Object.DestroyImmediate(clip); }
        }
    }
}

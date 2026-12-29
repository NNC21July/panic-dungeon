using System;
using System.Collections.Generic;
using System.Linq;
using DG.Tweening;
using UnityEditor;
using UnityEngine;

namespace TweenBaker
{
    internal sealed class TweenBakerWindow : EditorWindow
    {
        private sealed class CurveSelection
        {
            internal EditorCurveBinding Binding;
            internal AnimationCurve Curve;
            internal bool Expanded;
            internal readonly HashSet<int> Keys = new HashSet<int>();
        }

        private readonly List<CurveSelection> curves = new List<CurveSelection>();
        private readonly BakeOptions options = new BakeOptions();
        private AnimationClip clip;
        private bool followWindow = true;
        private string search = "";
        private string status = "Choose a clip and select at least two keys on each property.";
        private Vector2 scroll;
        private int quality = 1;
        private double nextClipCheck;

        [MenuItem("Window/Animation/Tween Baker")]
        private static void Open() => GetWindow<TweenBakerWindow>("Tween Baker");

        private void OnEnable()
        {
            Undo.undoRedoPerformed += Refresh;
            EditorApplication.update += FollowActiveClip;
            Refresh();
        }

        private void OnDisable()
        {
            Undo.undoRedoPerformed -= Refresh;
            EditorApplication.update -= FollowActiveClip;
        }

        private void FollowActiveClip()
        {
            if (!followWindow || EditorApplication.timeSinceStartup < nextClipCheck) return;
            nextClipCheck = EditorApplication.timeSinceStartup + 1;
            AnimationWindow window = FindAnimationWindow();
            if (window != null && window.animationClip != null && window.animationClip != clip)
            {
                clip = window.animationClip;
                Refresh();
                Repaint();
            }
        }

        private static AnimationWindow FindAnimationWindow()
        {
            return Resources.FindObjectsOfTypeAll<AnimationWindow>().FirstOrDefault();
        }

        private void Refresh()
        {
            curves.Clear();
            if (clip != null)
                foreach (var binding in AnimationUtility.GetCurveBindings(clip))
                {
                    if (!CurveBaker.IsSupported(binding)) continue;
                    var curve = AnimationUtility.GetEditorCurve(clip, binding);
                    if (curve != null && curve.length >= 2) curves.Add(new CurveSelection { Binding = binding, Curve = curve });
                }
            status = clip == null ? "Choose a clip and select at least two keys on each property." :
                $"Found {curves.Count} editable numeric properties. Select keys in this window.";
            Repaint();
        }

        private void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("Animation source", EditorStyles.boldLabel);
            bool newFollow = EditorGUILayout.ToggleLeft("Follow Animation window clip", followWindow);
            if (newFollow != followWindow) { followWindow = newFollow; nextClipCheck = 0; }
            EditorGUI.BeginChangeCheck();
            var newClip = (AnimationClip)EditorGUILayout.ObjectField("Animation Clip", clip, typeof(AnimationClip), false);
            if (EditorGUI.EndChangeCheck()) { clip = newClip; followWindow = false; Refresh(); }
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("Use Animation Window Clip"))
                {
                    AnimationWindow window = FindAnimationWindow();
                    if (window != null && window.animationClip != null) { clip = window.animationClip; Refresh(); }
                    else status = "Open the Animation window and choose a clip, or assign one above.";
                }
                if (GUILayout.Button("Refresh Keys")) Refresh();
            }
            EditorGUILayout.HelpBox(status, MessageType.Info);
            EditorGUILayout.LabelField("Properties and keys", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("Expand each property and tick two or more keys. Easing is applied between consecutive selected keys. Keys selected in Unity's Animation window are not imported.", MessageType.None);
            foreach (var item in curves)
            {
                string path = string.IsNullOrEmpty(item.Binding.path) ? "(root)" : item.Binding.path;
                item.Expanded = EditorGUILayout.Foldout(item.Expanded, $"{path} / {item.Binding.type.Name} / {item.Binding.propertyName}  ({item.Keys.Count} selected)", true);
                if (!item.Expanded) continue;
                EditorGUI.indentLevel++;
                Keyframe[] keys = item.Curve.keys;
                for (int i = 0; i < keys.Length; i++)
                {
                    bool wasSelected = item.Keys.Contains(i);
                    bool selected = EditorGUILayout.ToggleLeft($"{i + 1}:  {keys[i].time:0.######} s    value {keys[i].value:0.######}", wasSelected);
                    if (selected) item.Keys.Add(i); else item.Keys.Remove(i);
                }
                EditorGUI.indentLevel--;
            }
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Easing", EditorStyles.boldLabel);
            search = EditorGUILayout.TextField("Search presets", search);
            var choices = EasingEvaluator.Presets.Where(e => e.ToString().IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
            if (choices.Length > 0)
            {
                int index = Array.IndexOf(choices, options.Ease);
                int choice = EditorGUILayout.Popup("Preset", Mathf.Max(0, index), choices.Select(e => e.ToString()).ToArray());
                if (index >= 0 || !string.IsNullOrEmpty(search)) options.Ease = choices[choice];
            }
            else EditorGUILayout.HelpBox("No matching presets.", MessageType.Info);
            string easeName = options.Ease.ToString();
            if (easeName.Contains("Bounce"))
                options.BounceIntensity = EditorGUILayout.Slider(new GUIContent("Bounce Intensity", "Scales the rebounds without changing the endpoints. 1 is DOTween's original bounce."), options.BounceIntensity, 0f, 2f);
            if (easeName.Contains("Back") || easeName.Contains("Elastic"))
                options.Amplitude = EditorGUILayout.FloatField(easeName.Contains("Back") ? "Overshoot" : "Amplitude", options.Amplitude);
            if (easeName.Contains("Elastic")) options.Period = EditorGUILayout.FloatField("Period (0 = DOTween default)", options.Period);
            quality = EditorGUILayout.Popup("Quality", quality, new[] { "Low (8)", "Medium (16)", "High (32)", "Very High (64)", "Custom" });
            if (quality < 4) options.Subdivisions = new[] { 8, 16, 32, 64 }[quality];
            else options.Subdivisions = Mathf.Clamp(EditorGUILayout.IntField("Subdivisions", options.Subdivisions), 2, 256);
            options.Intermediate = (IntermediateHandling)EditorGUILayout.EnumPopup("Intermediate keys", options.Intermediate);
            EditorGUILayout.HelpBox("Preserve And Skip blocks intervals containing unselected keys. Ease Each Segment keeps them and eases between them. Replace removes them after confirmation.", MessageType.None);
            CurvePreview.Draw(options);

            string validation = CurveBaker.ValidateClip(clip);
            int count = curves.Count(c => c.Keys.Count >= 2);
            EditorGUILayout.LabelField($"Selected: {count} properties, {curves.Sum(c => c.Keys.Count)} keys");
            if (curves.Any(c => c.Keys.Count == 1)) EditorGUILayout.HelpBox("Properties with only one selected key are ignored. Select at least two keys on each property you want to bake.", MessageType.Warning);
            if (validation != null) EditorGUILayout.HelpBox(validation, MessageType.Warning);
            using (new EditorGUI.DisabledScope(validation != null || count == 0))
                if (GUILayout.Button("Apply Easing", GUILayout.Height(30))) Apply();
            EditorGUILayout.EndScrollView();
        }

        private void Apply()
        {
            string validation = CurveBaker.ValidateClip(clip);
            if (validation != null) { status = validation; return; }
            var selected = curves.Where(c => c.Keys.Count >= 2).ToArray();
            var bindings = new List<EditorCurveBinding>();
            var baked = new List<AnimationCurve>();
            int generated = 0, segments = 0;
            bool deleting = selected.Any(c => c.Keys.OrderBy(i => i).Zip(c.Keys.OrderBy(i => i).Skip(1), (a, b) => b - a > 1).Any(gap => gap));
            if (deleting && options.Intermediate == IntermediateHandling.Replace &&
                !EditorUtility.DisplayDialog("Replace intermediate keys?", "Unselected keys between the chosen endpoints will be deleted. Undo can restore them.", "Replace", "Cancel")) return;
            try
            {
                foreach (var item in selected)
                {
                    var current = AnimationUtility.GetEditorCurve(clip, item.Binding);
                    // Do not apply indices to a curve edited since this window last refreshed.
                    if (current == null || !SameKeys(item.Curve, current)) throw new InvalidOperationException("The clip changed since the keys were listed. Refresh and select them again.");
                    var result = CurveBaker.BakeCurve(current, item.Keys.ToList(), options, out int added, out int intervals);
                    bindings.Add(item.Binding); baked.Add(result); generated += added; segments += intervals;
                }
                if (bindings.Count == 0) throw new InvalidOperationException("Select at least two keys on a property.");
                Undo.IncrementCurrentGroup();
                int group = Undo.GetCurrentGroup();
                Undo.SetCurrentGroupName("Bake Tween Easing");
                Undo.RegisterCompleteObjectUndo(clip, "Bake Tween Easing");
                try { AnimationUtility.SetEditorCurves(clip, bindings.ToArray(), baked.ToArray()); EditorUtility.SetDirty(clip); }
                catch { Undo.RevertAllDownToGroup(group); throw; }
                Undo.CollapseUndoOperations(group);
                foreach (AnimationWindow window in Resources.FindObjectsOfTypeAll<AnimationWindow>()) window.Repaint();
                Refresh();
                status = $"Applied {options.Ease} to {bindings.Count} properties across {segments} segments; generated {generated} keys. Save the project to persist changes.";
            }
            catch (Exception e) { status = "Could not bake: " + e.Message; }
        }

        private static bool SameKeys(AnimationCurve a, AnimationCurve b)
        {
            if (a.length != b.length) return false;
            var ak = a.keys; var bk = b.keys;
            for (int i = 0; i < ak.Length; i++) if (ak[i].time != bk[i].time || ak[i].value != bk[i].value || ak[i].inTangent != bk[i].inTangent || ak[i].outTangent != bk[i].outTangent || ak[i].weightedMode != bk[i].weightedMode || ak[i].inWeight != bk[i].inWeight || ak[i].outWeight != bk[i].outWeight) return false;
            return true;
        }
    }
}

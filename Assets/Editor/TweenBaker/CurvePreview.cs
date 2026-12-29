using UnityEditor;
using UnityEngine;

namespace TweenBaker
{
    internal static class CurvePreview
    {
        internal static void Draw(BakeOptions options)
        {
            Rect r = GUILayoutUtility.GetRect(100, 170, GUILayout.ExpandWidth(true));
            if (Event.current.type != EventType.Repaint) return;
            EditorGUI.DrawRect(r, EditorGUIUtility.isProSkin ? new Color(.12f, .12f, .12f) : new Color(.8f, .8f, .8f));
            const int steps = 128;
            float min = 0, max = 1;
            for (int i = 0; i <= steps; i++)
            {
                float v = EasingEvaluator.Evaluate(options.Ease, (float)i / steps, options.Amplitude, options.Period, options.BounceIntensity);
                if (!float.IsNaN(v) && !float.IsInfinity(v)) { min = Mathf.Min(min, v); max = Mathf.Max(max, v); }
            }
            float pad = Mathf.Max(.1f, (max - min) * .12f); min -= pad; max += pad;
            Rect graph = new Rect(r.x + 12, r.y + 10, r.width - 24, r.height - 20);
            Vector3 Point(float t, float v) => new Vector3(graph.x + graph.width * t, graph.yMax - (v - min) / (max - min) * graph.height);
            Handles.BeginGUI();
            Handles.color = new Color(.5f, .5f, .5f, .6f);
            Handles.DrawLine(Point(0, 0), Point(1, 0)); Handles.DrawLine(Point(0, 1), Point(1, 1));
            Handles.color = new Color(.3f, .8f, 1f);
            Vector3 last = Point(0, EasingEvaluator.Evaluate(options.Ease, 0, options.Amplitude, options.Period, options.BounceIntensity));
            for (int i = 1; i <= steps; i++)
            {
                float t = (float)i / steps;
                float v = EasingEvaluator.Evaluate(options.Ease, t, options.Amplitude, options.Period, options.BounceIntensity);
                if (float.IsNaN(v) || float.IsInfinity(v)) continue;
                Vector3 next = Point(t, v); Handles.DrawLine(last, next); last = next;
            }
            Handles.color = Color.white;
            for (int i = 0; i <= options.Subdivisions; i++)
            {
                float t = (float)i / options.Subdivisions;
                float v = EasingEvaluator.Evaluate(options.Ease, t, options.Amplitude, options.Period, options.BounceIntensity);
                if (!float.IsNaN(v) && !float.IsInfinity(v)) Handles.DrawSolidDisc(Point(t, v), Vector3.forward, 2);
            }
            Handles.EndGUI();
        }
    }
}

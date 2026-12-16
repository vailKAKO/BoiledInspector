#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace BoiledInspector
{

    public static class KGUI
    {
        static readonly Stack<Color> Colors = new Stack<Color>();
        static readonly Stack<float> LabelWidths = new Stack<float>();
        static readonly Stack<bool> EnabledStates = new Stack<bool>();

        static GUIStyle boxStyle;
        static GUIStyle boxContentStyle;
        static GUIStyle boxHeaderStyle;

        static Color RailColor => EditorGUIUtility.isProSkin ? new Color(1f, 1f, 1f, 0.18f) : new Color(0f, 0f, 0f, 0.27f);
        static Color AccentColor => EditorGUIUtility.isProSkin ? new Color32(63, 191, 171, 255) : new Color32(11, 127, 114, 255);

        public static void BeginBox(string title = null)
        {
            boxStyle ??= new GUIStyle { margin = new RectOffset(3, 0, 3, 5), padding = new RectOffset(5, 0, 0, 0) };
            boxContentStyle ??= new GUIStyle { padding = new RectOffset(0, 0, 0, 0) };
            boxHeaderStyle ??= new GUIStyle(EditorStyles.boldLabel) { alignment = TextAnchor.MiddleLeft, padding = new RectOffset(4, 0, 0, 0), fontSize = 12 };

            var rect = EditorGUILayout.BeginVertical(boxStyle);
            if (Event.current.type == EventType.Repaint) EditorGUI.DrawRect(new Rect(rect.x, rect.y, 2f, rect.height), RailColor);

            if (!string.IsNullOrEmpty(title))
            {
                var header = GUILayoutUtility.GetRect(0f, 18f, GUILayout.ExpandWidth(true));
                GUI.Label(header, title, boxHeaderStyle);
            }

            EditorGUILayout.BeginVertical(boxContentStyle);
        }

        public static void EndBox()
        {
            EditorGUILayout.EndVertical();
            EditorGUILayout.EndVertical();
        }

        public static void PushColor(Color color)
        {
            Colors.Push(GUI.color);
            GUI.color = color;
        }

        public static void PopColor()
        {
            if (Colors.Count > 0) GUI.color = Colors.Pop();
        }

        public static void PushLabelWidth(float width)
        {
            LabelWidths.Push(EditorGUIUtility.labelWidth);
            EditorGUIUtility.labelWidth = width;
        }

        public static void PopLabelWidth()
        {
            if (LabelWidths.Count > 0) EditorGUIUtility.labelWidth = LabelWidths.Pop();
        }

        public static void PushEnabled(bool enabled)
        {
            EnabledStates.Push(GUI.enabled);
            GUI.enabled = enabled;
        }

        public static void PopEnabled()
        {
            if (EnabledStates.Count > 0) GUI.enabled = EnabledStates.Pop();
        }

        public static void Title(string title, bool horizontalLine = true)
        {
            GUILayout.Space(10f);
            var rect = GUILayoutUtility.GetRect(0f, EditorGUIUtility.singleLineHeight, GUILayout.ExpandWidth(true));
            if (Event.current.type == EventType.Repaint)
                EditorGUI.DrawRect(new Rect(rect.x + 3f, rect.y, 3f, rect.height), AccentColor);
            rect.xMin += 12f;
            GUI.Label(rect, title, EditorStyles.boldLabel);
            GUILayout.Space(3f);
        }
    }
}
#endif

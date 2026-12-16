using System;
using UnityEditor;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal static class RowChrome
    {
        public const string GripClass = "ki-row--grip";
        public const string GripSpaceClass = "ki-row--grip-space";
        public const string RemoveClass = "ki-row--remove";

        const float GripWidth = 16f;
        const float RemoveWidth = 20f;
        const float RemoveMargin = 1f;

        public static readonly Action<MeshGenerationContext> PaintRow = mgc =>
        {
            var row = mgc.visualElement;
            var size = row.layout.size;
            var height = size.y - row.resolvedStyle.borderBottomWidth;
            if (row.ClassListContains(GripClass)) PaintGrip(mgc, new Rect(0f, 0f, GripWidth, height), false);
            if (row.ClassListContains(RemoveClass)) PaintCross(mgc, new Rect(size.x - RemoveMargin - RemoveWidth, 0f, RemoveWidth, height), false);
        };

        static Color Ink(bool bright)
        {
            var ink = EditorGUIUtility.isProSkin ? Color.white : Color.black;
            ink.a = bright ? 1f : EditorGUIUtility.isProSkin ? 0.55f : 0.62f;
            return ink;
        }

        public static void PaintGrip(MeshGenerationContext mgc, Rect zone, bool bright)
        {
            if (!(zone.height > 0f)) return;
            const float dot = 2f;
            const float pitch = 4f;
            var left = zone.x + Mathf.Round((zone.width - (pitch + dot)) * 0.5f);
            var top = zone.y + Mathf.Round((zone.height - (pitch * 2f + dot)) * 0.5f);

            Color32 color = Ink(bright);
            var mesh = mgc.Allocate(24, 36);
            var v = 0;
            for (var column = 0; column < 2; column++)
            {
                for (var line = 0; line < 3; line++)
                {
                    var x0 = left + column * pitch;
                    var y0 = top + line * pitch;
                    var x1 = x0 + dot;
                    var y1 = y0 + dot;
                    mesh.SetNextVertex(new Vertex { position = new Vector3(x0, y0, Vertex.nearZ), tint = color });
                    mesh.SetNextVertex(new Vertex { position = new Vector3(x1, y0, Vertex.nearZ), tint = color });
                    mesh.SetNextVertex(new Vertex { position = new Vector3(x1, y1, Vertex.nearZ), tint = color });
                    mesh.SetNextVertex(new Vertex { position = new Vector3(x0, y1, Vertex.nearZ), tint = color });
                    mesh.SetNextIndex((ushort)v);
                    mesh.SetNextIndex((ushort)(v + 1));
                    mesh.SetNextIndex((ushort)(v + 2));
                    mesh.SetNextIndex((ushort)v);
                    mesh.SetNextIndex((ushort)(v + 2));
                    mesh.SetNextIndex((ushort)(v + 3));
                    v += 4;
                }
            }
        }

        public static void PaintCross(MeshGenerationContext mgc, Rect zone, bool bright)
        {
            if (!(zone.height > 0f)) return;
            const float arm = 3.5f;

            const float halfThick = 0.625f * 0.70710678f;

            var cx = zone.x + zone.width * 0.5f;
            var cy = zone.y + Mathf.Round(Mathf.Min(zone.height, 20f)) * 0.5f;

            Color32 color = Ink(bright);
            var mesh = mgc.Allocate(8, 12);

            mesh.SetNextVertex(new Vertex { position = new Vector3(cx - arm + halfThick, cy - arm - halfThick, Vertex.nearZ), tint = color });
            mesh.SetNextVertex(new Vertex { position = new Vector3(cx + arm + halfThick, cy + arm - halfThick, Vertex.nearZ), tint = color });
            mesh.SetNextVertex(new Vertex { position = new Vector3(cx + arm - halfThick, cy + arm + halfThick, Vertex.nearZ), tint = color });
            mesh.SetNextVertex(new Vertex { position = new Vector3(cx - arm - halfThick, cy - arm + halfThick, Vertex.nearZ), tint = color });

            mesh.SetNextVertex(new Vertex { position = new Vector3(cx + arm + halfThick, cy - arm + halfThick, Vertex.nearZ), tint = color });
            mesh.SetNextVertex(new Vertex { position = new Vector3(cx - arm + halfThick, cy + arm + halfThick, Vertex.nearZ), tint = color });
            mesh.SetNextVertex(new Vertex { position = new Vector3(cx - arm - halfThick, cy + arm - halfThick, Vertex.nearZ), tint = color });
            mesh.SetNextVertex(new Vertex { position = new Vector3(cx + arm - halfThick, cy - arm - halfThick, Vertex.nearZ), tint = color });

            mesh.SetNextIndex(0); mesh.SetNextIndex(1); mesh.SetNextIndex(2);
            mesh.SetNextIndex(0); mesh.SetNextIndex(2); mesh.SetNextIndex(3);
            mesh.SetNextIndex(4); mesh.SetNextIndex(5); mesh.SetNextIndex(6);
            mesh.SetNextIndex(4); mesh.SetNextIndex(6); mesh.SetNextIndex(7);
        }

        public sealed class Grip : VisualElement
        {
            bool hovered;

            public Grip()
            {
                AddToClassList("ki-collection__handle");
                tooltip = "Drag to reorder";
                generateVisualContent += mgc => PaintGrip(mgc, new Rect(Vector2.zero, layout.size), hovered);
                RegisterCallback<PointerEnterEvent>(_ => SetHovered(true));
                RegisterCallback<PointerLeaveEvent>(_ => SetHovered(false));
            }

            void SetHovered(bool value)
            {
                if (hovered == value) return;
                hovered = value;
                MarkDirtyRepaint();
            }
        }

        public sealed class RemoveMark : VisualElement
        {
            bool hovered;

            public RemoveMark(Action remove)
            {
                AddToClassList("ki-row__remove");
                AddToClassList("ki-collection__remove");
                tooltip = "Remove";
                focusable = true;
                generateVisualContent += mgc => PaintCross(mgc, new Rect(Vector2.zero, layout.size), hovered);
                RegisterCallback<ClickEvent>(_ => remove());
                RegisterCallback<NavigationSubmitEvent>(_ => remove());
                RegisterCallback<PointerEnterEvent>(_ => SetHovered(true));
                RegisterCallback<PointerLeaveEvent>(_ => SetHovered(false));
            }

            void SetHovered(bool value)
            {
                if (hovered == value) return;
                hovered = value;
                MarkDirtyRepaint();
            }
        }
    }
}

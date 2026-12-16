using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{
    internal abstract partial class CollectionElement
    {
        void MakeAnimatedDraggable(VisualElement handle, VisualElement row, int index, int firstOnPage)
        {
            handle.focusable = true;
            List<VisualElement> dragRows = null;
            Rect[] bounds = null;
            var source = 0;
            var hasUnbuiltTail = false;
            var startSize = 0;
            uint[] startHashes = null;
            var destination = 0;
            var pointerStart = 0f;
            var pointerId = -1;
            VisualElement placeholder = null;
            VisualElement originalParent = null;
            var originalChildIndex = 0;
            var reparenting = false;
            StyleEnum<Overflow> previousOverflow = default;

            bool OverTail(float y) => hasUnbuiltTail && y > bounds[bounds.Length - 1].yMax;

            void Reset(bool commit)
            {
                if (dragRows == null) return;
                var target = firstOnPage + destination;
                var activeRows = dragRows;
                dragRows = null;
                bounds = null;
                foreach (var item in activeRows)
                {
                    item.RemoveFromClassList("ki-list__row--animated");
                    item.style.translate = StyleKeyword.Null;
                }
                row.RemoveFromClassList("ki-list__row--lifted");
                row.style.position = StyleKeyword.Null;
                row.style.left = StyleKeyword.Null;
                row.style.top = StyleKeyword.Null;
                row.style.width = StyleKeyword.Null;
                row.style.height = StyleKeyword.Null;
                if (row.parent == Body)
                {
                    reparenting = true;
                    originalParent.Insert(originalChildIndex, row);
                    reparenting = false;
                }

                placeholder.RemoveFromHierarchy();
                placeholder = null;
                Body.style.overflow = previousOverflow;

                var hashes = startHashes;
                startHashes = null;
                if (commit && index != target && CollectionStillMatches(startSize, hashes)) Move(index, target);
            }

            handle.RegisterCallback<PointerDownEvent>(evt =>
            {
                if (evt.button != 0 || dragRows != null) return;
                if (!Body.Contains(row) || rows == null || !Context.Tree.CanResume(row)) return;
                startSize = Property.arraySize;
                startHashes = CanChangeStructure(startSize) ? ReadCollectionHashes(startSize) : null;
                if (startHashes == null) return;
                handle.Focus();
                dragRows = Rows();

                hasUnbuiltTail = rows.HasMore;
                bounds = new Rect[dragRows.Count];
                source = dragRows.IndexOf(row);
                destination = source;
                for (var i = 0; i < dragRows.Count; i++)
                {
                    bounds[i] = dragRows[i].worldBound;
                    if (i != source) dragRows[i].AddToClassList("ki-list__row--animated");
                }
                var originalBounds = row.layout;
                var inBody = Body.WorldToLocal(row.worldBound.position);
                originalParent = row.parent;
                originalChildIndex = originalParent.IndexOf(row);
                placeholder = new VisualElement { pickingMode = PickingMode.Ignore };
                placeholder.style.height = originalBounds.height;
                placeholder.style.flexShrink = 0;
                originalParent.Insert(originalChildIndex, placeholder);
                row.style.position = Position.Absolute;
                row.style.left = inBody.x - Body.resolvedStyle.borderLeftWidth;
                row.style.top = inBody.y - Body.resolvedStyle.borderTopWidth;
                row.style.width = originalBounds.width;
                row.style.height = originalBounds.height;
                if (originalParent == Body) row.BringToFront();
                else
                {

                    reparenting = true;
                    Body.Add(row);
                    reparenting = false;
                    handle.Focus();
                }

                previousOverflow = Body.style.overflow;
                Body.style.overflow = Overflow.Hidden;
                row.AddToClassList("ki-list__row--lifted");
                pointerStart = evt.position.y;
                pointerId = evt.pointerId;
                handle.CapturePointer(pointerId);
                evt.StopPropagation();
            });
            handle.RegisterCallback<PointerMoveEvent>(evt =>
            {
                if (dragRows == null) return;
                var delta = Mathf.Clamp(evt.position.y - pointerStart,
                    Body.worldBound.yMin + Body.resolvedStyle.borderTopWidth - bounds[source].yMin,
                    Body.worldBound.yMax - Body.resolvedStyle.borderBottomWidth - bounds[source].yMax);
                row.style.translate = new Translate(0, delta);
                var center = bounds[source].center.y + evt.position.y - pointerStart;
                destination = source;
                for (var i = source + 1; i < bounds.Length; i++)
                    if (center >= bounds[i].center.y) destination = i;
                for (var i = source - 1; i >= 0; i--)
                    if (center <= bounds[i].center.y) destination = i;
                if (OverTail(evt.position.y)) destination = source;
                for (var i = 0; i < dragRows.Count; i++)
                {
                    if (i == source) continue;
                    var offset = i > source && i <= destination ? -bounds[source].height :
                        i < source && i >= destination ? bounds[source].height : 0;
                    dragRows[i].style.translate = new Translate(0, offset);
                }
                evt.StopPropagation();
            });
            handle.RegisterCallback<PointerUpEvent>(evt =>
            {
                if (dragRows == null) return;
                Reset(!OverTail(evt.position.y));
                handle.ReleasePointer(evt.pointerId);
                evt.StopPropagation();
            });
            handle.RegisterCallback<PointerCaptureOutEvent>(_ => Reset(false));
            handle.RegisterCallback<PointerCancelEvent>(_ => Reset(false));
            handle.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                if (!reparenting) Reset(false);
            });
            handle.RegisterCallback<KeyDownEvent>(evt =>
            {
                if (evt.keyCode != KeyCode.Escape || dragRows == null) return;
                Reset(false);
                handle.ReleasePointer(pointerId);
                evt.StopPropagation();
            });
        }
    }
}

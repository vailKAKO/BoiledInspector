using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal abstract class BuildSequence
    {
        const float FallbackItemHeight = 20f;

        internal const int BlockSize = 24;

        internal const string BlockClass = "ki-block";

        internal static void CollectItems(VisualElement container, List<VisualElement> items)
        {
            foreach (var child in container.Children())
            {
                if (!child.ClassListContains(BlockClass))
                {
                    items.Add(child);
                    continue;
                }

                foreach (var item in child.Children()) items.Add(item);
            }
        }

        readonly VisualElement container;
        readonly bool inBlocks;
        VisualElement placeholder;
        VisualElement block;
        VisualElement tailBlock;
        VisualElement lastPlaced;
        float fixedItemHeight;
        readonly int total;
        int end;
        int blocks;
        int built;
        int next;

        protected BuildSequence(VisualElement container, int total, bool inBlocks, float fixedItemHeight = 0f)
        {
            this.container = container;

            this.inBlocks = inBlocks && total > BlockSize;
            this.fixedItemHeight = this.inBlocks ? fixedItemHeight : 0f;
            this.total = total;
            end = total;
        }

        public bool IsCancelled { get; private set; }
        public bool HasMore => !IsCancelled && next < end;
        public VisualElement Container => container;

        public void Cancel()
        {
            IsCancelled = true;
            secondaryPendingSpan?.Placeholder.RemoveFromHierarchy();
            secondaryPendingSpan = null;
            RemovePlaceholder();
        }

        sealed class SecondaryPendingSpan
        {
            public int Next, End;
            public VisualElement Placeholder, Block, TailBlock;
        }

        SecondaryPendingSpan secondaryPendingSpan;

        void SwapWithSecondaryPendingSpan()
        {
            (next, secondaryPendingSpan.Next) = (secondaryPendingSpan.Next, next);
            (end, secondaryPendingSpan.End) = (secondaryPendingSpan.End, end);
            (placeholder, secondaryPendingSpan.Placeholder) = (secondaryPendingSpan.Placeholder, placeholder);
            (block, secondaryPendingSpan.Block) = (secondaryPendingSpan.Block, block);
            (tailBlock, secondaryPendingSpan.TailBlock) = (secondaryPendingSpan.TailBlock, tailBlock);
        }

        static float Distance(Rect bounds, float y) => Mathf.Max(bounds.yMin - y, y - bounds.yMax);

        bool SecondaryPendingSpanIsCloser(Rect view) => secondaryPendingSpan != null &&
            Distance(secondaryPendingSpan.Placeholder.worldBound, view.center.y) < Distance(PendingBounds, view.center.y);

        internal int GapCount => secondaryPendingSpan == null ? 1 : 2;

        internal Rect GapBounds(int index) => index == 0 ? PendingBounds : secondaryPendingSpan.Placeholder.worldBound;

        internal float PendingHeight => PendingBounds.height + (secondaryPendingSpan == null ? 0f : secondaryPendingSpan.Placeholder.worldBound.height);

        internal bool PreferTail(ScrollView scroll)
        {
            if (fixedItemHeight <= 0f || scroll == null || placeholder == null) return false;
            var view = scroll.contentViewport.worldBound;
            if (SecondaryPendingSpanIsCloser(view)) SwapWithSecondaryPendingSpan();
            if (block == null) return false;
            var bounds = PendingBounds;
            var above = view.yMin - bounds.yMin;
            var below = bounds.yMax - view.yMax;
            if (!(view.height > 0f && above > view.height && bounds.yMax > view.yMin - view.height)) return false;
            if (secondaryPendingSpan == null && Mathf.Min(above, below) > 4f * view.height)
            {
                if (!UniformRows()) return false;

                var start = next + Mathf.FloorToInt(above / fixedItemHeight) - 1;
                if (start > next && start < end)
                {
                    secondaryPendingSpan = new SecondaryPendingSpan { Next = next, End = start, Placeholder = placeholder, Block = block };
                    next = start;
                    block = null;
                    placeholder = new VisualElement { pickingMode = PickingMode.Ignore };
                    placeholder.AddToClassList("ki-pending");
                    container.Insert(container.IndexOf(secondaryPendingSpan.Placeholder) + 1, placeholder);
                }
                return false;
            }

            return below <= above && (tailBlock != null || UniformRows());
        }

        bool UniformRows()
        {

            foreach (var child in container.Children())
            {
                if (!child.ClassListContains(BlockClass)) continue;
                if (!Mathf.Approximately(child.layout.height, fixedItemHeight * child.childCount)) return false;
                foreach (var row in child.Children())
                    if (!Mathf.Approximately(row.layout.height, fixedItemHeight)) return false;
            }
            return true;
        }

        bool OverGap(float y, Rect bounds, int stop) => y > bounds.yMin && (stop == total || y < bounds.yMax);

        internal bool IsPendingDrop(float pointerY) => HasMore && (OverGap(pointerY, PendingBounds, end) ||
            secondaryPendingSpan != null && OverGap(pointerY, secondaryPendingSpan.Placeholder.worldBound, secondaryPendingSpan.End));

        internal int PageSlot(int slot, float pointerY, ref float lineY)
        {
            if (!HasMore) return slot;
            if (IsPendingDrop(pointerY)) return -1;
            if (secondaryPendingSpan != null && secondaryPendingSpan.Next < next) slot = OffsetSlotAcrossPendingSpan(slot, pointerY, ref lineY, secondaryPendingSpan.Next, secondaryPendingSpan.End, secondaryPendingSpan.Placeholder.worldBound);
            slot = OffsetSlotAcrossPendingSpan(slot, pointerY, ref lineY, next, end, PendingBounds);
            if (secondaryPendingSpan != null && secondaryPendingSpan.Next > next) slot = OffsetSlotAcrossPendingSpan(slot, pointerY, ref lineY, secondaryPendingSpan.Next, secondaryPendingSpan.End, secondaryPendingSpan.Placeholder.worldBound);
            return slot;
        }

        static int OffsetSlotAcrossPendingSpan(int slot, float pointerY, ref float lineY, int first, int stop, Rect bounds)
        {
            if (slot < first) return slot;
            if (slot == first && pointerY <= bounds.yMin)
            {

                lineY = bounds.yMin;
                return first;
            }
            return slot + stop - first;
        }

        public void BuildNext(InspectorTree tree, bool fromTail = false)
        {
            var element = Create(fromTail ? --end : next++);
            if (element != null)
            {
                if (fromTail) PrependToTail(element);
                else
                {
                    Place(element);
                    lastPlaced = element;
                }
                tree.Bind(element);
            }

            if (next < end) return;
            RemovePlaceholder();
            if (secondaryPendingSpan == null) return;
            SwapWithSecondaryPendingSpan();
            secondaryPendingSpan = null;
        }

        void PrependToTail(VisualElement element)
        {
            if (tailBlock == null || tailBlock.childCount >= BlockSize)
            {
                tailBlock = new VisualElement { pickingMode = PickingMode.Ignore };
                tailBlock.AddToClassList(BlockClass);
                container.Insert(container.IndexOf(placeholder) + 1, tailBlock);
                blocks++;
            }

            built++;
            tailBlock.Insert(0, element);
        }

        void Place(VisualElement element)
        {
            built++;
            if (!inBlocks)
            {
                Insert(element);
                return;
            }

            if (block == null || block.childCount >= BlockSize)
            {
                block = new VisualElement { pickingMode = PickingMode.Ignore };
                block.AddToClassList(BlockClass);
                Insert(block);
                blocks++;
            }

            block.Add(element);
        }

        void Insert(VisualElement element)
        {

            if (placeholder == null) container.Add(element);
            else
            {
                var last = container.childCount - 1;
                container.Insert(container[last] == placeholder ? last : container.IndexOf(placeholder), element);
            }
        }

        internal int NextItemUnits => AtomicUnits(next);

        protected virtual int AtomicUnits(int index) => 1;

        protected abstract VisualElement Create(int index);

        public void UpdatePlaceholder()
        {
            if (!HasMore) return;
            if (placeholder == null)
            {
                placeholder = new VisualElement { pickingMode = PickingMode.Ignore };
                placeholder.AddToClassList("ki-pending");
                container.Add(placeholder);
            }

            if (fixedItemHeight > 0f)
            {

                var measured = block == null ? 0f : block[0].layout.height;
                if (secondaryPendingSpan == null && tailBlock == null && measured > 0f && !Mathf.Approximately(measured, fixedItemHeight)) fixedItemHeight = 0f;
                else
                {
                    if (secondaryPendingSpan != null) secondaryPendingSpan.Placeholder.style.height = fixedItemHeight * (secondaryPendingSpan.End - secondaryPendingSpan.Next);
                    AverageItemHeight = fixedItemHeight;
                    placeholder.style.height = fixedItemHeight * (end - next);
                    return;
                }
            }

            placeholder.style.height = AverageItemHeight * (end - next);
        }

        internal void SampleLaidOutHeight()
        {
            if (fixedItemHeight > 0f || placeholder == null || lastPlaced == null || !(lastPlaced.layout.width > 0f)) return;

            var items = container.childCount - 1 + (inBlocks ? built - blocks : 0);
            var height = container.layout.height - placeholder.layout.height;
            if (items > 0 && height > 0f) AverageItemHeight = Mathf.Max(1f, height / items);
        }

        public float AverageItemHeight { get; private set; } = FallbackItemHeight;

        Rect PendingBounds => placeholder != null ? placeholder.worldBound : default;

        void RemovePlaceholder()
        {
            placeholder?.RemoveFromHierarchy();
            placeholder = null;
        }
    }
}

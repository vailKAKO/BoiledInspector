using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    internal sealed class InspectorTree
    {
        const long TickMilliseconds = 100;

        struct Updater
        {
            public VisualElement Owner;
            public Action Update;
            public bool WasAttached;
            public UpdaterLifetime Lifetime;
            public int DetachVersion;
        }

        sealed class UpdaterLifetime
        {
            public int DetachVersion;
        }

        static readonly ConditionalWeakTable<VisualElement, UpdaterLifetime> UpdaterLifetimes = new ConditionalWeakTable<VisualElement, UpdaterLifetime>();
        static readonly EventCallback<DetachFromPanelEvent> ObserveUpdaterDetach = evt =>
        {
            var owner = (VisualElement)evt.target;
            if (UpdaterLifetimes.TryGetValue(owner, out var lifetime)) lifetime.DetachVersion++;
            owner.UnregisterCallback(ObserveUpdaterDetach);
        };

        const int MinInitialUnits = 24;
        const int MaxInitialUnits = 400;

        const int InitialUnitMargin = 2;

        const float DefaultViewportHeight = 900f;
        const float DefaultUnitHeight = 20f;

        const string ViewportHeightKey = "BoiledInspector.ViewportHeight";
        const string UnitHeightKeyPrefix = "BoiledInspector.UnitHeight.";

        static float knownViewportHeight = SessionState.GetFloat(ViewportHeightKey, DefaultViewportHeight);
        static readonly Dictionary<Type, float> KnownUnitHeights = new Dictionary<Type, float>();

        int totalUnits;
        bool removedBuildUnits;

        internal bool IsSearchFiltered { get; set; }
        internal InspectorSearchBar SearchBar { get; set; }

        bool pendingNeedsPrune;
        bool lightRowsRemoved;

        internal void RowsRemoved()
        {
            removedBuildUnits = true;
            lightRowsRemoved = true;
            pendingNeedsPrune = true;
        }

        void PruneCancelledBuilds()
        {
            if (!pendingNeedsPrune || inBuildWindow) return;
            pendingNeedsPrune = false;

            if (Root.panel == null) pending.RemoveAll(static sequence => sequence.IsCancelled);
            else pending.RemoveAll(static sequence => sequence.IsCancelled || sequence.Container.panel == null);
        }

        void PauseIdlePump()
        {
            pump?.Pause();

            lastScrollTurnStartedAt = -1.0;
        }

        const int SliceUnits = 24;

        const int BackgroundSliceUnits = 6;
        const int ScrollingSliceUnits = 4;

        const int CatchUpSliceUnits = 8;
        const double CatchUpSliceBudgetMilliseconds = 4.0;

        const int ScrollingAheadUnits = 8;
        const double ScrollingAheadBudgetMilliseconds = 3.0;

        const int MaxScrollingTurnUnits = 16;
        const double ScrollActivationCooldownSeconds = 0.12;

        const double InitialBudgetMilliseconds = 8.0;
        const double SliceBudgetMilliseconds = 5.0;
        const double BackgroundSliceBudgetMilliseconds = 2.5;
        const double ScrollingSliceBudgetMilliseconds = 1.5;

        const long PumpIntervalMilliseconds = 10;

        const double ScrollingPumpIntervalMilliseconds = 3.0;

        const long PumpTickMilliseconds = 1;

        const double ScrollingTurnMilliseconds = 1000.0 / 120.0;

        const float MaxScrollingSliceScale = 3f;

        double lastScrollTurnStartedAt = -1.0;

        const int MinFillUnits = 4;

        readonly List<Updater> structureUpdaters = new List<Updater>();
        readonly List<Updater> updaters = new List<Updater>();
        bool isRefreshing;
        bool refreshAgain;

        readonly List<BuildSequence> pending = new List<BuildSequence>();
        readonly System.Diagnostics.Stopwatch buildClock = new System.Diagnostics.Stopwatch();
        double budgetMilliseconds;
        int budgetUnits;
        int spentUnits;
        bool inBuildWindow;
        int nestedSequenceInsertIndex = -1;
        IVisualElementScheduledItem pump;

        public SerializedObject SerializedObject { get; }
        public UnityEngine.Object[] Targets { get; }
        public object DirectTarget { get; }
        public Type TargetType { get; }
        public VisualElement Root { get; }
        public ValueNode RootNode { get; }

        PrefabKind[] prefabKinds;
        PrefabSelection? selectedPrefabs;
        public PrefabSelection SelectedPrefabs => selectedPrefabs ??= new PrefabSelection(Targets, prefabKinds ??= new PrefabKind[Targets.Length]);

        bool[] prefabStorageTargets;
        bool hasPrefabStorageTargets;

        internal bool HasPrefabStorageTargets
        {
            get
            {
                if (prefabStorageTargets != null) return hasPrefabStorageTargets;
                prefabStorageTargets = new bool[Targets.Length];
                for (var i = 0; i < Targets.Length; i++)
                {
                    var prefab = Targets[i] is Component component && component != null && LegacyPrefabEdits.IsPrefabContext(component);
                    prefabStorageTargets[i] = prefab;
                    if (prefab) hasPrefabStorageTargets = true;
                }
                return hasPrefabStorageTargets;
            }
        }

        internal bool IsPrefabStorageTarget(int index) => HasPrefabStorageTargets && prefabStorageTargets[index];

        bool checkedPrefabFieldWriteBlock;
        string prefabFieldWriteBlock;

        internal string PrefabFieldWriteBlock
        {
            get
            {
                if (checkedPrefabFieldWriteBlock) return prefabFieldWriteBlock;
                checkedPrefabFieldWriteBlock = true;
                var field = TypeLayout.Get(TargetType).SerializedDataField;
                if (field == null) return null;
                foreach (var target in Targets)
                {
                    if (!(target is MonoBehaviour component) || component == null || !(field.GetValue(component) is KSerializedData data)) continue;
                    KSerialization.ResolvePendingPrefabFields(component, in data);
                    var problem = KSerialization.PrefabFieldWriteBlock(component, in data);
                    if (problem != null) return prefabFieldWriteBlock = problem;
                }
                return null;
            }
        }

        SerializedObject[] prefabOverrideViews;
        int[] prefabOverrideViewTicks;
        int prefabOverrideTick;

        internal SerializedObject PrefabOverrideView(int index)
        {
            if (Targets[index] == null) return null;
            prefabOverrideViews ??= new SerializedObject[Targets.Length];
            prefabOverrideViewTicks ??= new int[Targets.Length];
            var view = prefabOverrideViews[index];
            if (view == null)
                prefabOverrideViews[index] = view = new SerializedObject(Targets[index]);
            else if (prefabOverrideViewTicks[index] != prefabOverrideTick)
                view.UpdateIfRequiredOrScript();
            prefabOverrideViewTicks[index] = prefabOverrideTick;
            return view;
        }

        bool? isPrefabAsset;
        bool? isPrefabInstance;

        public bool IsPrefabAsset
        {
            get
            {
                if (isPrefabAsset.HasValue) return isPrefabAsset.Value;
                var target = Targets.Length > 0 ? Targets[0] : null;
                var inStage = target is Component component && UnityEditor.SceneManagement.PrefabStageUtility.GetPrefabStage(component.gameObject) != null;
                isPrefabAsset = target != null && (PrefabUtility.IsPartOfPrefabAsset(target) || inStage);
                return isPrefabAsset.Value;
            }
        }

        public bool IsPrefabInstance
        {
            get
            {
                if (isPrefabInstance.HasValue) return isPrefabInstance.Value;
                var target = Targets.Length > 0 ? Targets[0] : null;
                isPrefabInstance = target != null && !IsPrefabAsset && PrefabUtility.IsPartOfPrefabInstance(target);
                return isPrefabInstance.Value;
            }
        }

        public bool IsInInlineEditor { get; set; }

        public bool BindsLateContent { get; set; }

        public InspectorTree(SerializedObject serializedObject, VisualElement root)
        {
            SerializedObject = serializedObject;
            Targets = serializedObject.targetObjects;
            TargetType = serializedObject.targetObject.GetType();
            Root = root;
            RootNode = new RootValueNode(this);

            root.schedule.Execute(Refresh).Every(TickMilliseconds);
            root.TrackSerializedObjectValue(serializedObject, _ =>
            {
                MarkDataChanged();
                Refresh();
            });
            RegisterGeometryRecording();
            root.RegisterCallback<WheelEvent>(_ => NoteScrolled(), TrickleDown.TrickleDown);
            root.RegisterCallback<PointerDownEvent>(_ => FlushPendingHover(), TrickleDown.TrickleDown);
            root.RegisterCallback<PointerMoveEvent>(_ => { if (!IsScrolling) FlushPendingHover(); });
            root.RegisterCallback<AttachToPanelEvent>(_ =>
            {
                Undo.undoRedoPerformed += RefreshAfterUndo;
                if (pending.Count == 0) PauseIdlePump();
                var scroll = Root.GetFirstAncestorOfType<ScrollView>();
                if (scroll != null) WatchScroll(scroll);
            });
            root.RegisterCallback<DetachFromPanelEvent>(_ =>
            {
                Undo.undoRedoPerformed -= RefreshAfterUndo;
                if (prefabOverrideViews != null)
                {
                    foreach (var view in prefabOverrideViews) view?.Dispose();
                    prefabOverrideViews = null;
                    prefabOverrideViewTicks = null;
                }
                UnwatchScroll();
            });
        }

        public InspectorTree(object directTarget, VisualElement root)
        {
            DirectTarget = directTarget ?? throw new ArgumentNullException(nameof(directTarget));
            Targets = Array.Empty<UnityEngine.Object>();
            TargetType = directTarget.GetType();
            Root = root;
            RootNode = new RootValueNode(this);

            root.schedule.Execute(Refresh).Every(TickMilliseconds);
            RegisterGeometryRecording();
        }

        public bool UseLightFields { get; set; }

        LabelAligner aligner;

        public LabelAligner Aligner => aligner ??= new LabelAligner(this);

        readonly List<LightField> lights = new List<LightField>();
        int dataVersion;
        int shownVersion = -1;
        int ticksSinceForcedRefresh;

        public void RegisterLight(LightField light) => lights.Add(light);

        public void MarkDataChanged()
        {
            dataVersion++;
            ContentVersion++;
        }

        internal int ContentVersion { get; private set; }

        public int DataVersion => dataVersion;

        public int UndoVersion { get; private set; }

        internal void PruneLightRows<T>(List<T> rows) where T : class, IAlignedRow
        {
            var kept = 0;
            for (var i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (!row.IsAlive) continue;
                var element = row.Element;
                if (element.panel == null && !Root.Contains(element))
                {
                    RestoreWhenAttached(rows, row);
                    continue;
                }
                if (kept != i) rows[kept] = row;
                kept++;
            }
            if (kept < rows.Count) rows.RemoveRange(kept, rows.Count - kept);
        }

        static void RestoreWhenAttached<T>(List<T> rows, T row) where T : class, IAlignedRow
        {
            void Restore(AttachToPanelEvent evt)
            {
                if (evt.target != row.Element) return;
                row.Element.UnregisterCallback<AttachToPanelEvent>(Restore);
                if (row.IsAlive) rows.Add(row);
            }

            row.Element.RegisterCallback<AttachToPanelEvent>(Restore);
        }

        void RefreshLights()
        {

            if (++ticksSinceForcedRefresh >= 5)
            {
                ticksSinceForcedRefresh = 0;
                dataVersion++;
            }

            if (shownVersion == dataVersion) return;
            shownVersion = dataVersion;
            for (var i = lights.Count - 1; i >= 0; i--)
            {
                var light = lights[i];
                if (light.IsActivated) lightRowsRemoved = true;
                else if (light.panel != null) light.Refresh();
                else if (!Root.Contains(light)) lightRowsRemoved = true;
            }
            if (!lightRowsRemoved) return;
            lightRowsRemoved = false;
            PruneLightRows(lights);
            aligner?.Prune();
        }

        public bool IsProgressive { get; set; }

        public bool HasPendingBuild => pending.Count > 0;

        bool HasBudget => !IsProgressive || spentUnits < budgetUnits && buildClock.Elapsed.TotalMilliseconds < budgetMilliseconds;

        public void SpendUnit()
        {
            spentUnits++;
            totalUnits++;
            WorkCounters.UnitsBuilt++;
        }

        void OpenWindow(int units, double milliseconds)
        {
            inBuildWindow = true;
            budgetUnits = units;
            budgetMilliseconds = milliseconds;
            spentUnits = 0;
            buildClock.Restart();
        }

        public void BeginInitialBuild()
        {
            if (!KnownUnitHeights.TryGetValue(TargetType, out var unitHeight))
            {
                unitHeight = SessionState.GetFloat(UnitHeightKeyPrefix + TargetType.FullName, DefaultUnitHeight);
                KnownUnitHeights[TargetType] = unitHeight;
            }

            var screenful = Mathf.CeilToInt(knownViewportHeight / Mathf.Max(1f, unitHeight)) + InitialUnitMargin;
            lastActivityTime = EditorApplication.timeSinceStartup;
            OpenWindow(Mathf.Clamp(screenful, MinInitialUnits, MaxInitialUnits), InitialBudgetMilliseconds);
        }

        internal static bool TryGetKnownUnitHeight(Type type, out float height) => KnownUnitHeights.TryGetValue(type, out height);

        void RecordGeometry()
        {
            var scroll = Root.GetFirstAncestorOfType<ScrollView>();

            if (scroll == null) return;

            var viewportHeight = scroll.contentViewport.layout.height;
            if (!float.IsNaN(viewportHeight) && viewportHeight > 0f && Mathf.Abs(viewportHeight - knownViewportHeight) >= 1f)
            {
                knownViewportHeight = viewportHeight;
                SessionState.SetFloat(ViewportHeightKey, viewportHeight);
            }

            if (removedBuildUnits || IsSearchFiltered) return;
            var builtHeight = Root.layout.height;
            foreach (var sequence in pending) builtHeight -= sequence.PendingHeight;
            if (totalUnits <= 0 || float.IsNaN(builtHeight) || builtHeight <= 0f) return;

            foreach (var updater in structureUpdaters)
                if (updater.Owner is CollectionElement collection && collection.HasHiddenRows(Root)) return;
            var unitHeight = builtHeight / totalUnits;
            if (KnownUnitHeights.TryGetValue(TargetType, out var previous) && Mathf.Abs(previous - unitHeight) < 0.05f) return;
            KnownUnitHeights[TargetType] = unitHeight;
            SessionState.SetFloat(UnitHeightKeyPrefix + TargetType.FullName, unitHeight);
        }

        public void EndInitialBuild()
        {
            inBuildWindow = false;
            AfterWindow();
        }

        public void Run(BuildSequence sequence)
        {
            if (inBuildWindow)
            {
                Advance(sequence);
                return;
            }

            lastActivityTime = EditorApplication.timeSinceStartup;
            OpenWindow(SliceUnits, SliceBudgetMilliseconds);
            try
            {
                Advance(sequence);
            }
            finally
            {
                inBuildWindow = false;
                AfterWindow();
            }
        }

        bool CanStart(BuildSequence sequence)
        {
            if (!HasBudget) return false;

            if (!IsProgressive || spentUnits == 0 || sequence.NextItemUnits <= budgetUnits - spentUnits) return true;

            budgetUnits = spentUnits;
            return false;
        }

        void Advance(BuildSequence sequence)
        {
            while (sequence.HasMore)
            {
                if (!CanStart(sequence))
                {
                    Defer(sequence);
                    return;
                }

                sequence.BuildNext(this);
            }
        }

        void Defer(BuildSequence sequence)
        {

            if (nestedSequenceInsertIndex >= 0) pending.Insert(nestedSequenceInsertIndex++, sequence);
            else pending.Add(sequence);
        }

        void AfterWindow()
        {
            PruneCancelledBuilds();
            if (IsSearchFiltered) SearchBar?.RefilterQueuedTabs();
            if (pending.Count == 0)
            {
                PauseIdlePump();
                return;
            }
            foreach (var sequence in pending) sequence.UpdatePlaceholder();
            if (pump == null) pump = Root.schedule.Execute(Pump).Every(PumpTickMilliseconds).StartingIn(PumpIntervalMilliseconds);
            else pump.Resume();

            if (fillRegistered) return;
            fillRegistered = true;
            Root.RegisterCallback<GeometryChangedEvent>(_ => FillVisibleArea());
        }

        void RegisterGeometryRecording()
        {
            Root.RegisterCallback<GeometryChangedEvent>(_ => RecordGeometry());
        }

        bool fillRegistered;
        bool filledSincePump;
        double lastSliceEndTime;

        void FillVisibleArea()
        {
            if (pending.Count == 0 || inBuildWindow || filledSincePump) return;

            if (IsScrolling && EditorApplication.timeSinceStartup - lastSliceEndTime < 0.008) return;
            var missing = MissingVisibleItems();
            if (missing <= 0) return;

            filledSincePump = true;

            if (IsScrolling) RunSlice(Mathf.Clamp(missing + 1, MinFillUnits, ScrollingSliceUnits), ScrollingSliceBudgetMilliseconds);
            else RunSlice(Mathf.Clamp(missing + 1, MinFillUnits, SliceUnits));
        }

        const float BuildAheadScreens = 1f;

        const float ScrollingBuildAheadScreens = 0.5f;

        internal double IdleBuildDelaySeconds { get; set; } = 0.3;

        double lastActivityTime;
        double lastScrollTime = -1.0;
        VisualElement pendingHoverOwner;
        Action pendingHoverActivation;

        ScrollView watchedScroll;

        public bool IsScrolling => lastScrollTime >= 0.0 && EditorApplication.timeSinceStartup - lastScrollTime < ScrollActivationCooldownSeconds;

        internal void NoteScrolled()
        {
            var now = EditorApplication.timeSinceStartup;

            if (!IsScrolling) lastScrollTurnStartedAt = now;
            lastActivityTime = now;
            lastScrollTime = now;
        }

        internal void DeferHoverActivation(VisualElement owner, Action activate)
        {
            if (pendingHoverOwner == owner) pendingHoverActivation += activate;
            else
            {
                pendingHoverOwner = owner;
                pendingHoverActivation = activate;
            }
        }

        internal void FlushPendingHover()
        {
            var activate = pendingHoverActivation;
            if (activate == null) return;
            var owner = pendingHoverOwner;
            pendingHoverOwner = null;
            pendingHoverActivation = null;
            if (owner.panel != null) activate();
        }

        bool IsUnbuiltPartNear(float aheadScreens = BuildAheadScreens)
        {
            var scroll = Root.GetFirstAncestorOfType<ScrollView>();

            if (scroll == null) return true;
            WatchScroll(scroll);

            var viewport = scroll.contentViewport.worldBound;
            var limit = viewport.yMax + viewport.height * aheadScreens;
            foreach (var sequence in pending)
            {
                if (sequence.IsCancelled) continue;
                for (var gap = 0; gap < sequence.GapCount; gap++)
                {
                    var bounds = sequence.GapBounds(gap);

                    if (bounds.height <= 0f || bounds.yMin < limit && bounds.yMax > viewport.yMin - viewport.height) return true;
                }
            }

            return false;
        }

        void WatchScroll(ScrollView scroll)
        {
            if (watchedScroll == scroll) return;
            UnwatchScroll();
            watchedScroll = scroll;
            scroll.verticalScroller.valueChanged += OnScrolled;
        }

        void UnwatchScroll()
        {
            if (watchedScroll == null) return;
            watchedScroll.verticalScroller.valueChanged -= OnScrolled;
            watchedScroll = null;
        }

        void OnScrolled(float _)
        {
            NoteScrolled();
        }

        public bool TopUpVisibleArea()
        {
            if (pending.Count == 0 || inBuildWindow) return false;
            var missing = MissingVisibleItems();
            if (missing <= 0) return false;
            RunSlice(Mathf.Clamp(missing + 1, MinFillUnits, SliceUnits));
            return true;
        }

        int MissingVisibleItems()
        {
            var scroll = Root.GetFirstAncestorOfType<ScrollView>();
            if (scroll == null) return pending.Count > 0 ? SliceUnits : 0;
            var viewport = scroll.contentViewport.worldBound;
            var missing = 0f;
            foreach (var sequence in pending)
            {
                if (sequence.IsCancelled) continue;
                for (var gap = 0; gap < sequence.GapCount; gap++)
                {
                    var bounds = sequence.GapBounds(gap);
                    if (bounds.height <= 0f || bounds.yMin >= viewport.yMax || bounds.yMax <= viewport.yMin) continue;
                    var visibleHeight = Mathf.Min(bounds.yMax, viewport.yMax) - Mathf.Max(bounds.yMin, viewport.yMin);
                    missing += visibleHeight / sequence.AverageItemHeight;
                }
            }

            return Mathf.CeilToInt(missing);
        }

        public bool IsVisibleAreaComplete => pending.Count == 0 || !IsUnbuiltPartVisible();

        bool IsUnbuiltPartVisible()
        {
            var scroll = Root.GetFirstAncestorOfType<ScrollView>();
            if (scroll == null) return true;
            var viewport = scroll.contentViewport.worldBound;
            foreach (var sequence in pending)
            {
                if (sequence.IsCancelled) continue;
                for (var gap = 0; gap < sequence.GapCount; gap++)
                {
                    var bounds = sequence.GapBounds(gap);
                    if (bounds.height > 0f && bounds.yMin < viewport.yMax && bounds.yMax > viewport.yMin) return true;
                }
            }

            return false;
        }

        void RunSlice(int units = SliceUnits, double budgetMs = SliceBudgetMilliseconds)
        {
            OpenWindow(units, budgetMs);
            try
            {
                ProcessPending();
            }
            finally
            {
                inBuildWindow = false;
                nestedSequenceInsertIndex = -1;
            }

            if (IsSearchFiltered) SearchBar?.RefilterQueuedTabs();
            foreach (var sequence in pending) sequence.UpdatePlaceholder();
            lastSliceEndTime = EditorApplication.timeSinceStartup;
        }

        double lastPumpTime;

        public bool IsBackgroundBuildSuspended { get; set; }

        internal void Pump()
        {

            filledSincePump = false;
            PruneCancelledBuilds();
            if (pending.Count == 0)
            {
                PauseIdlePump();
                return;
            }

            if (IsBackgroundBuildSuspended)
            {
                lastScrollTurnStartedAt = -1.0;
                TopUpVisibleArea();
                return;
            }

            var now = EditorApplication.timeSinceStartup;
            if (IsScrolling)
            {

                if ((now - lastSliceEndTime) * 1000.0 < ScrollingPumpIntervalMilliseconds) return;

                var sinceLastTurn = lastScrollTurnStartedAt < 0.0 ? 0.0 : (now - lastScrollTurnStartedAt) * 1000.0;
                lastScrollTurnStartedAt = now;
                var units = GetScrollingTurnBudget(sinceLastTurn, out var timeBudget);
                if (units <= 0) return;
                lastPumpTime = now;
                RunSlice(units, timeBudget);
            }
            else
            {

                if ((now - lastPumpTime) * 1000.0 < PumpIntervalMilliseconds) return;
                if (!IsUnbuiltPartNear(BuildAheadScreens) && now - lastActivityTime < IdleBuildDelaySeconds) return;
                lastPumpTime = now;
                RunSlice(BackgroundSliceUnits, BackgroundSliceBudgetMilliseconds);
            }

            if (pending.Count == 0) pump?.Pause();
        }

        internal int GetScrollingTurnBudget(double elapsedMilliseconds, out double timeBudget)
        {
            var scale = Mathf.Clamp((float)(elapsedMilliseconds / ScrollingTurnMilliseconds), 1f, MaxScrollingSliceScale);
            var units = UnitsToKeepAhead(scale, out var catchingUp);

            timeBudget = catchingUp ? CatchUpSliceBudgetMilliseconds : ScrollingAheadBudgetMilliseconds * scale;
            return units;
        }

        int UnitsToKeepAhead(float scale, out bool catchingUp)
        {
            catchingUp = false;
            var scroll = Root.GetFirstAncestorOfType<ScrollView>();
            if (scroll == null) return ScrollingAheadUnits;
            WatchScroll(scroll);

            var viewport = scroll.contentViewport.worldBound;
            var top = viewport.yMin - viewport.height;
            var limit = viewport.yMax + viewport.height * ScrollingBuildAheadScreens;

            if (!KnownUnitHeights.TryGetValue(TargetType, out var unitHeight) || !(unitHeight >= 1f)) unitHeight = DefaultUnitHeight;
            var needed = 0f;
            var jumped = false;
            foreach (var sequence in pending)
            {
                if (sequence.IsCancelled) continue;
                for (var gap = 0; gap < sequence.GapCount; gap++)
                {
                    var bounds = sequence.GapBounds(gap);

                    if (bounds.height <= 0f) return Mathf.Min(Mathf.FloorToInt(ScrollingAheadUnits * scale), MaxScrollingTurnUnits);
                    if (bounds.yMin >= limit || bounds.yMax <= top) continue;
                    needed += (Mathf.Min(bounds.yMax, limit) - Mathf.Max(bounds.yMin, top)) / Mathf.Min(sequence.AverageItemHeight, unitHeight);

                    jumped |= bounds.yMin <= viewport.yMin && bounds.yMax > viewport.yMin;
                }
            }

            catchingUp = jumped;
            var cap = jumped ? CatchUpSliceUnits : Mathf.Min(Mathf.FloorToInt(ScrollingAheadUnits * scale), MaxScrollingTurnUnits);
            return Mathf.Min(cap, Mathf.CeilToInt(needed));
        }

        internal bool CanResume(VisualElement element) => IsAlive && CollectionElement.CanResumeInside(element);

        void ProcessPending()
        {
            while (pending.Count > 0 && HasBudget)
            {
                var sequence = pending[0];
                pending.RemoveAt(0);

                if (sequence.IsCancelled || Root.panel != null && sequence.Container.panel == null) continue;

                if (!CanResume(sequence.Container))
                {
                    sequence.Cancel();
                    continue;
                }

                if (IsProgressive) sequence.SampleLaidOutHeight();
                nestedSequenceInsertIndex = 0;
                var fromTail = IsProgressive && sequence.PreferTail(watchedScroll);
                while (sequence.HasMore && CanStart(sequence)) sequence.BuildNext(this, fromTail);
                if (sequence.HasMore) pending.Insert(nestedSequenceInsertIndex, sequence);
            }
        }

        public void CompleteBuild()
        {
            var wasProgressive = IsProgressive;
            IsProgressive = false;
            inBuildWindow = true;
            try
            {
                ProcessPending();
            }
            finally
            {
                inBuildWindow = false;
                nestedSequenceInsertIndex = -1;
                IsProgressive = wasProgressive;
            }
            if (IsSearchFiltered) SearchBar?.RefilterQueuedTabs();
        }

        public void AddUpdater(VisualElement owner, Action update) => AddUpdater(updaters, owner, update);

        public void AddStructureUpdater(VisualElement owner, Action update) => AddUpdater(structureUpdaters, owner, update);

        static void AddUpdater(List<Updater> updates, VisualElement owner, Action update)
        {
            var updater = new Updater { Owner = owner, Update = update, WasAttached = owner.panel != null };
            if (!updater.WasAttached)
            {

                var lifetime = UpdaterLifetimes.GetValue(owner, static _ => new UpdaterLifetime());
                updater.Lifetime = lifetime;
                updater.DetachVersion = lifetime.DetachVersion;
                owner.RegisterCallback(ObserveUpdaterDetach);
            }

            updates.Add(updater);
            Run(update);
        }

        public void Refresh()
        {

            if (isRefreshing)
            {
                refreshAgain = true;
                return;
            }

            isRefreshing = true;
            try
            {
                var passes = 0;
                do
                {
                    refreshAgain = false;
                    RefreshStructureBeforeValues();
                } while (refreshAgain && ++passes < 4);
            }
            finally
            {
                isRefreshing = false;
            }
        }

        void RefreshAfterUndo()
        {
            if (!IsAlive) return;
            SerializedObject.Update();
            UndoVersion++;
            MarkDataChanged();
            Refresh();
        }

        void RefreshStructureBeforeValues()
        {
            if (!IsAlive) return;

            selectedPrefabs = null;
            prefabOverrideTick++;

            RunUpdaters(structureUpdaters);
            if (!IsScrolling && pendingHoverActivation != null) FlushPendingHover();
            RefreshLights();
            RunUpdaters(updaters);
        }

        static void RunUpdaters(List<Updater> updates)
        {

            var registeredBeforeThisPass = updates.Count;
            for (var i = 0; i < registeredBeforeThisPass; i++)
            {
                var updater = updates[i];
                if (updater.Owner.panel == null)
                {
                    if (updater.WasAttached || updater.Lifetime != null && updater.Lifetime.DetachVersion != updater.DetachVersion)
                        updater.Update = null;
                    updates[i] = updater;
                    continue;
                }

                if (!updater.WasAttached)
                {
                    updater.WasAttached = true;
                    updates[i] = updater;
                }

                if (updater.Update != null) Run(updater.Update);
            }

            updates.RemoveAll(static updater => updater.Update == null);
        }

        bool IsAlive
        {
            get
            {
                if (SerializedObject == null) return DirectTarget != null;
                try
                {
                    return SerializedObject.targetObject != null;
                }
                catch (Exception e) when (e is NullReferenceException || e is ArgumentNullException)
                {

                    return false;
                }
            }
        }

        static void Run(Action update)
        {
            try
            {
                update();
            }
            catch (Exception e)
            {
                Debug.LogException(e);
            }
        }

        public void Bind(VisualElement element)
        {
            if (BindsLateContent && SerializedObject != null) element.Bind(SerializedObject);
        }

        public void BeginDirectChange(string undoName, bool dirty = true)
        {
            if (SerializedObject == null) return;
            SerializedObject.ApplyModifiedProperties();
            if (dirty) Undo.RecordObjects(Targets, undoName);
        }

        public void EndDirectChange(bool dirty = true)
        {
            if (SerializedObject != null)
            {
                if (dirty)
                {
                    foreach (var target in Targets)
                    {
                        if (target == null) continue;
                        EditorUtility.SetDirty(target);
                        if (PrefabUtility.IsPartOfPrefabInstance(target)) PrefabUtility.RecordPrefabInstancePropertyModifications(target);
                    }
                }

                SerializedObject.Update();
            }

            MarkDataChanged();
            Refresh();
        }
    }
}

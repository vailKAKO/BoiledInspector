using System;
using System.IO;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace BoiledInspector.Editor
{

    public abstract class KEditorWindow : EditorWindow
    {
        const double SaveInterval = 0.5;
        SerializedObject serializedWindow;
        ScrollView windowScroll;
        [NonSerialized] bool dataInitialized;
        [NonSerialized] bool persistenceActive;
        [NonSerialized] bool saveFailed;
        [NonSerialized] bool loadFailed;
        [NonSerialized] string pendingData;
        bool warnedAboutData;
        double nextDataCheck;
        [NonSerialized] string lastData;
        [NonSerialized] string observedPath;
        [NonSerialized] string observedDiskData;
        [NonSerialized] string initialUnsavedData;
        [NonSerialized] string recoveryData;
        [NonSerialized] string recoveryPath;
        [NonSerialized] bool warnedAboutConflict;

        protected virtual bool SavesWindowData => true;

        protected virtual string WindowDataPath => "UserSettings/BoiledInspector/Windows/" + GetType().FullName + ".json";

        protected string WindowDataRecoveryPath => recoveryPath;

        protected virtual void SaveWindowData()
        {
            if (!SavesWindowData || loadFailed) return;
            try
            {
                var data = pendingData ?? WindowDataStore.Capture(this);
                if (data == lastData) return;
                var path = Path.GetFullPath(WindowDataPath);
                var expected = string.Equals(path, observedPath, StringComparison.Ordinal) ? observedDiskData : null;
                if (!WindowDataStore.TryWrite(path, expected, data))
                {

                    if (lastData == null && data == initialUnsavedData)
                    {
                        lastData = data;
                        return;
                    }

                    saveFailed = true;
                    SaveConflictRecovery(data);
                    if (!warnedAboutConflict)
                    {
                        warnedAboutConflict = true;
                        Debug.LogWarning("BoiledInspector did not overwrite window data for " + GetType().FullName +
                            ": the file changed since this window loaded or saved it. The edits are in " + recoveryPath + ".");
                    }
                    return;
                }
                observedPath = path;
                observedDiskData = data;
                initialUnsavedData = null;
                lastData = data;
            }
            catch (Exception exception)
            {
                saveFailed = true;
                WarnAboutData(exception);
            }
        }

        void SaveConflictRecovery(string data)
        {
            if (recoveryData == data) return;

            recoveryPath ??= Path.GetFullPath("UserSettings/BoiledInspector/WindowRecovery/" +
                GetType().FullName + "-" + Guid.NewGuid().ToString("N") + ".json");
            WindowDataStore.Write(recoveryPath, data);
            recoveryData = data;
        }

        protected virtual void LoadWindowData()
        {
            if (!SavesWindowData) return;
            try
            {
                var path = Path.GetFullPath(WindowDataPath);
                var disk = WindowDataStore.Read(path);
                if (disk != null)
                {
                    if (recoveryPath != null) SaveConflictRecovery(WindowDataStore.Capture(this));
                    WindowDataStore.Restore(this, disk);
                    lastData = WindowDataStore.Capture(this);
                    initialUnsavedData = null;
                }
                else
                {
                    lastData = null;
                    initialUnsavedData = WindowDataStore.Capture(this);
                }

                observedPath = path;
                observedDiskData = disk;
                loadFailed = false;

                recoveryPath = recoveryData = null;
                warnedAboutConflict = false;
            }
            catch (Exception exception)
            {
                BlockSavingAfterLoadFailure(exception);
            }
        }

        protected void InitializeWindowData()
        {
            if (dataInitialized) return;
            dataInitialized = true;
            if (SavesWindowData)
            {
                try
                {
                    LoadWindowData();
                }
                catch (Exception exception)
                {
                    BlockSavingAfterLoadFailure(exception);
                }
            }
            nextDataCheck = EditorApplication.timeSinceStartup + SaveInterval;
        }

        protected virtual void CreateGUI()
        {
            InitializeWindowData();
            BoiledInspectorEditor.ApplyStyle(rootVisualElement);
            windowScroll?.Unbind();
            windowScroll?.RemoveFromHierarchy();
            serializedWindow?.Dispose();
            serializedWindow = new SerializedObject(this);
            var scroll = windowScroll = new ScrollView();
            scroll.style.flexGrow = 1f;
            var content = BoiledInspectorEditor.Build(serializedWindow, out _, true, false, BoiledInspectorSettings.instance.UseLightFields);
            content.AddToClassList("ki-window");

            content.AddToClassList(InspectorElement.ussClassName);
            scroll.Add(content);
            rootVisualElement.Add(scroll);
            content.Bind(serializedWindow);
        }

        void CheckWindowData()
        {
            var now = EditorApplication.timeSinceStartup;
            if (!persistenceActive || !dataInitialized || !SavesWindowData || loadFailed || now < nextDataCheck) return;
            nextDataCheck = now + SaveInterval;
            FlushWindowData();
        }

        void FlushWindowData()
        {
            if (!dataInitialized || !SavesWindowData || loadFailed || pendingData != null) return;
            try
            {
                var data = WindowDataStore.Capture(this);
                if (data == lastData || data == recoveryData) return;
                pendingData = data;
                saveFailed = false;
                SaveWindowData();
                if (!saveFailed) lastData = data;
            }
            catch (Exception exception)
            {
                WarnAboutData(exception);
            }
            finally
            {
                pendingData = null;
            }
        }

        void UnsubscribeWindowData()
        {
            persistenceActive = false;
            EditorApplication.update -= CheckWindowData;
            AssemblyReloadEvents.beforeAssemblyReload -= FlushWindowData;
            EditorApplication.quitting -= FlushWindowData;
        }

        void BlockSavingAfterLoadFailure(Exception exception)
        {

            loadFailed = true;
            WarnAboutData(exception);
        }

        void WarnAboutData(Exception exception)
        {
            if (warnedAboutData) return;
            warnedAboutData = true;
            Debug.LogWarning("BoiledInspector could not read or write window data for " + GetType().FullName + ": " + exception.Message +
                (loadFailed ? " Automatic saving is off until the data loads successfully; the existing file is unchanged." : string.Empty));
        }

        protected virtual void OnEnable()
        {
            UnsubscribeWindowData();
            persistenceActive = true;
            nextDataCheck = EditorApplication.timeSinceStartup + SaveInterval;
            EditorApplication.update += CheckWindowData;
            AssemblyReloadEvents.beforeAssemblyReload += FlushWindowData;
            EditorApplication.quitting += FlushWindowData;
        }

        protected virtual void OnDisable()
        {
            FlushWindowData();
            UnsubscribeWindowData();
        }

        protected virtual void OnDestroy()
        {
            FlushWindowData();
            UnsubscribeWindowData();
            serializedWindow?.Dispose();
        }
    }
}

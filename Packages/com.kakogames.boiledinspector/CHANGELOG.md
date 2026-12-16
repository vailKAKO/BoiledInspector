# Changelog

[日本語](CHANGELOG.ja.md)

## [0.1.2] - 2026-12-16

- Fixed rows drawing outside their list during animated reordering in Unity 6.0 through 6.2. These versions now use the same clipping as Unity 2022.3.
- BoiledInspector now checks the Unity method's parameter list rather than the Unity version to decide whether the standard property menu needs legacy handling.
- Fixed a one-pixel row shift when the input control appears for enum fields in Unity 2023.1 and 2023.2, and for toggles with Japanese labels in Unity 2023.2.
- On Unity 6.5 and later, BoiledInspector uses Unity's `EntityId` for object references, the Hierarchy, and edit previews. The existing data format is unchanged.
- Preserved the existing icons and text styling with the new `HelpBox` layout in Unity 6.5 and later.


## [0.1.1] - 2026-12-16

- Added support for Unity 2022.3.62f1 and updated the minimum version used by Package Manager.
- On Unity 2022.3, fields marked `[SceneObjectsOnly]` no longer show a drop highlight when a Prefab asset is dragged over them.
- Reattaching an Inspector that has finished building no longer restarts the build when nothing is pending.
- Inspector messages now use images that don't require an SVG importer.
- Fixed rows drawing outside their list during animated reordering in Unity 2022.3.

## [0.1.0] - 2026-12-16

First working version.

### Attributes and controls

- When editing multiple targets, `ValueDropdown` shows only choices common to all targets and rechecks the choices and current values before writing. Fixed duplicate list entries and incorrect matches from rounding large integers. A value that cannot be assigned no longer leaves an empty row.
- Lists of different lengths cannot be resized or reordered together. The Inspector no longer applies a deletion twice to a list shared by multiple targets or lets edits to an existing set entry break lookup and removal.
- Editing flags or ranges across selected targets preserves each target's untouched bits or other endpoint. Child and scene object filters no longer clear existing references automatically.
- Existing saved data is kept when a corrupt number is read or when writing a cycle is cut short. A `readonly` field that cannot be saved with `[KSerializeField]` is shown as uneditable with an explanation.
- `RequiredIn` reports missing values for the specified prefab kinds. `DisallowModificationsIn` prevents editing the field in those contexts and reports existing overrides without reverting them.
- Added `OnlyChangeValueOnConfirm`, `DropdownWidth`, and `DropdownHeight` to `ValueDropdown`. Use them to apply a choice once on confirmation and to set the popup's minimum width and height.
- Added `VisibleWhen` and `EditableWhen` alongside `ShowIf` and `EnableIf`. The two new attributes always treat the second argument as a comparison value, even for a bool. Existing declarations keep their meaning.
- `Toggle` uses a nested object's bool member as a header switch. Expanding or collapsing the contents is a separate action.
- Added `ShowIn`, `HideIn`, `EnableIn`, and `DisableIn` to control visibility and editing by `PrefabKind`.
- On Unity-serialized lists and arrays, `ValueDropdown` lets you choose the regular row editor (`DrawDropdownForListElements = false`) and the regular add action (`DisableListAddButtonBehaviour = true`) independently.
- **You may need to update your code.** A positional bool in the second argument of `ShowIf` and `HideIf` selects the animation setting. To compare values, use `optionalValue: false` or `optionalValue: true` before recompiling. Visibility changes immediately regardless of this setting.
- Use the named argument `ValuesGetter` to override the source of choices for `ValueDropdown`. With an appended picker, you can disable just the regular input field.
- Buttons show the latest return value for each target. Set `DrawResult = false` to hide it. Set `DirtyOnClick = false` to skip automatic Undo registration, marking objects dirty, and recording prefab overrides. `Name` and `ButtonHeight` also accept named arguments.
- `ButtonGroup` and `ResponsiveButtonGroup` draw methods as buttons on their own. Labels and heights specified with `Button` take precedence. `ButtonGroup` also accepts an order argument.
- `DisableInInlineEditors` keeps a member visible but disables editing inside an inline editor.

### Appearance and drawing

- Both editor themes now use neutral group rails and teal title and tab accents. Message colors reflect severity. Count badges are smaller and progress bars are slimmer.
- Fixed progress bars losing an explicitly specified color when its RGB matched the old default. Long values get their own space beside the bar.
- Fixed light-theme styling applying the lightweight field layout to Inspector and window roots. Verified that stand-ins and input fields line up in both themes.
- Added a UI Toolkit Inspector for MonoBehaviour and ScriptableObject types without custom editors.
- Labels: `LabelText`, `LabelWidth`, `HideLabel`, `SuffixLabel`, `PropertyTooltip`.
- Decoration: `Title`, `InfoBox`, `GUIColor`, `PropertySpace`, `Indent`, `PropertyOrder`.
- Conditions: `ShowIf`, `HideIf`, `EnableIf`, `DisableIf`, `ReadOnly`, and Play and Edit mode variants.
- Values: `MinValue`, `MaxValue`, `Required`, `ValidateInput`, `OnValueChanged`, `ShowInInspector`, `InlineProperty`, `DisplayAsString`.
- Methods: `Button`, `OnInspectorGUI`.
- Collections: `ListDrawerSettings`, `TableList`, `TableColumnWidth`, `HideInTables`.
- `ValueDropdown` opens a searchable popup.
- Fields and display: `PropertyRange`, `MinMaxSlider`, `ProgressBar`, `EnumToggleButtons`, `ToggleLeft`, `MultiLineProperty`, `FilePath`, `FolderPath`, `InlineButton`, `PreviewField`, `InlineEditor`, `AssetsOnly`, `SceneObjectsOnly`, `DetailedInfoBox`, `HideMonoScript`.
- Added a type picker to `[SerializeReference]` fields. Use `TypeFilter` to narrow the choices.
- Buttons can call methods that take arguments.
- `OnCollectionChanged` runs when the collection changes.
- Added a page to Project Settings.

### First display and scrolling

- BoiledInspector builds the visible part of the Inspector first, then builds the rest over subsequent frames.
- Lightweight table cells turn into input controls when the pointer or keyboard focus reaches their row.
- Number fields, text fields, enums, and checkboxes start as lightweight stand-ins at the same pixel positions as the input controls. They switch to the controls on interaction (`BoiledInspectorSettings.UseLightFields`).
- Each row paints its own drag handle and remove icon until you interact with it.
- Items more than a screen below the bottom of the window are built when idle or as you scroll toward them.
- Sizes used to estimate the initial build survive script reloads.
- The benchmark is in `Tests/Benchmark`, with results in `docs/benchmark.md`.
- `InspectorProbe` measures first display and repaint times for objects and assets in any project.
- Fixed neighboring columns shifting a few pixels when one field in a horizontal group switched from a stand-in to an input control.
- Scrolling into unbuilt content replenishes the portion of the half-screen buffer consumed each frame. This keeps the visible area filled while the wheel turns. Runs of more than 24 members or rows are split into blocks to limit each step's cost in long Inspectors. We compared scrolling against Unity's standard Inspector with `ScrollBenchmark` (see `docs/benchmark.md`).
- `InspectorProbe.MeasureScroll` / `StartScroll` and `ScrollBenchmark` report a frame-by-frame breakdown of scrolling costs.
- Reduced checkbox stand-ins from 4 elements to 1–2. `LightInlineRow` flattens single horizontal groups and skips callbacks for empty columns. `RowChrome` draws raw meshes. Offscreen `IMGUIContainer` hosts are culled.
- During scrolling, hover activation is deferred (`InspectorTree.IsScrolling`) so a field passing under a stationary pointer doesn't build an input control. Background builds now use `6` units per slice. Offscreen build-ahead pauses during active scrolling. `Pump` and `FillVisibleArea` share a per-frame slice limit.

### Editor windows and extension APIs

- `KEditorWindow` draws the window from its attributes and saves its fields to a file. It restores them when you reopen the window, reload scripts, or restart. The default path is per user under `UserSettings/BoiledInspector/Windows/`. Override `WindowDataPath` to save elsewhere, for example under `ProjectSettings/` to share state with your team. You can override `SaveWindowData` / `LoadWindowData` or turn saving off with `SavesWindowData`. `KMenuEditorWindow` saves the selected page the same way.
- `KMenuEditorWindow` offers a searchable, collapsible tree on the left and details for Unity assets or plain C# objects on the right.
- `[Button]` accepts serializable classes and structs, arrays, `List<T>`, and `Nullable<T>` as arguments. Edit them inside the button's box. Top-level classes and structs start expanded. Types without editors show their values as read-only text.
- To create a custom group, derive from `PropertyGroupAttribute` and implement `AttributeGroupDrawer<T>` in an editor assembly. A path can place it inside or around built-in groups.
- A group attribute on a `[Serializable]` class or struct groups all its members whether it is the inspected object, a nested field, or a list element. It no longer groups the field that holds that type.
- Custom drawers, decorators, and group drawers use constructor calls compiled once per class.
- Extension APIs: `AttributeDrawer<T>`, `AttributeDecorator<T>`, `InspectorMember`.
- Added `Order` to `AttributeDrawer` and `AttributeDecorator`. Decorators apply in ascending order. When several drawers target one member, the first to accept it draws it.
- `AttributeProcessor` adds or changes attributes from code. `KGUI` provides helpers for IMGUI inside the Inspector.
- `[OnInspectorDisable]` runs on the Inspector editor's `OnDisable`. Selection changes run Disable, Destroy, Dispose, then the next Init. Closing the window runs only Dispose. A script reload runs Dispose, Disable, Init.
- `[OnInspectorDestroy]` runs when the editor is destroyed. `[OnInspectorDispose]` runs when its elements leave the panel.

### Hierarchy

- All options in *Project Settings > BoiledInspector > Hierarchy* are off by default. You can enable per-row active toggles and component icons, tree lines, row dividers, and alternating backgrounds.
- Deleting a header or separator created with *GameObject > BoiledInspector* preserves its children. Deletion uses Unity's public command events. Only the context menu's Delete uses a one-time reflection lookup. If a future Unity version renames it, BoiledInspector warns once and falls back to Unity's default behavior.
- You can remove headers and separators from builds and Play mode or keep them. `HierarchyDecorationHandling.RemoveInBuild` removes them from builds only, keeping them in Play mode.
- Hierarchy decoration settings now take effect on the next incremental build. Previously a clean build was required.

### Serialization and collections

- `[KSerializeField]` saves types Unity doesn't serialize by default, including `Dictionary`, `HashSet`, tuples, nullable values, and nested combinations, without changing their types. Derive from `KSerializedMonoBehaviour` / `KSerializedScriptableObject` or call `KSerialization.Save` / `Load`. No other package is required. Use it with `[NonSerialized]`. Inspector edits support Undo.
- Unchanged values aren't serialized again. BoiledInspector reads as much damaged data as possible without overwriting it until a value actually changes. Use `[ShowSerializedData]` to inspect what was saved.
- Mark a MonoBehaviour, ScriptableObject, or `[Serializable]` class `partial` and the source generator adds save code without changing the base class. Compile errors KI0001, KI0002, and KI0004 report when this isn't possible for a Unity object. The Inspector flags unsaved `[KSerializeField]` fields. The owner saves each value in a `[KSerializeField]` field only once.
- *Project Settings > BoiledInspector > Compile-Time Checks* is off by default. KI0005 reports a compile error only when a Unity-serialized field holds a `[Serializable]` class or struct inline and the analyzer can prove that neither Unity nor the save code saves a nested `[KSerializeField]` field. It suggests a fix for the specific cause. The analyzer is a separate DLL that runs only during editor compilation when enabled (`BOILEDINSPECTOR_COMPILE_CHECKS`). Add a reference to `BoiledInspector.CompileChecks` in asmdefs. The Inspector no longer warns about unsaved fields that Unity already saves.
- Reflected values (`[ShowInInspector]`, `[KSerializeField]`) display tuples on a single row and nullable values with a toggle. You can add and remove entries in lists, arrays, dictionaries, and sets. `ShowInInspector` also supports non-serialized objects, lists, dictionaries, and `ISet<T>`.
- `SerializableTuple<T1, T2>` and `SerializableTuple<T1, T2, T3>` use a single row when each item fits one field, or separate labeled rows otherwise. Both convert to and from C# tuples.
- Edit `SerializableDictionary<TKey, TValue>` in a table. Added `DictionaryDrawerSettings`. `SerializableHashSet<T>` warns about duplicates, and `SerializableNullable<T>` places the toggle and the value on one row.
- `ListDrawerSettings` adds a size field, alternating backgrounds (full row, label column only, or none), a border, row selection (none, single, multiple, with Shift and Ctrl), and selection and choice callbacks. Other rows move aside during a drag to show the insertion point.
- `OnCollectionChanged` can receive a `CollectionChangeInfo` with the change type (add, remove, move, or value), index, and previous and new values.
- Fixed an `ObjectDisposedException` when removing rows, shrinking a list, or undoing an addition. Stand-ins had read removed elements before the rows were rebuilt.
- Fixed drags counting rows in nested lists as drop targets.
- Drag table rows to reorder them. `TableList(HideToolbar = true)` hides the toolbar. Drag a column header edge to resize or double-click to reset it. Widths are saved per user.
- `[TableMatrix]` edits two-dimensional and jagged arrays as grids. It supports a custom IMGUI `DrawElementMethod`.

### Other attributes and samples

- `[DrawWithUnity]` uses Unity's standard Inspector for a member or a whole type and ignores BoiledInspector's display attributes. Hand-built elements now have Unity's property menu and prefab override indicators.
- `[PreviewField(Below = true)]` places the preview below the field. Fixed `ObjectFieldAlignment.Center` aligning the preview to the right like `Right`. It now centers it.
- Added prefab conditions, `EnableGUI`, `ChildGameObjectsOnly`, `RequiredListLength`, `DelayedProperty`, `Wrap`, `OnInspectorInit`, `OnInspectorDispose`, `OnStateUpdate`, `CustomContextMenu`, `Searchable`, `EnumPaging`, `ColorPalette`, `AssetList`, `AssetSelector`, `CustomValueDrawer`, `ResponsiveButtonGroup`, and `ValueDropdown(AppendNextDrawer = true)`.
- Groups: `HorizontalGroup`, `VerticalGroup`, `BoxGroup`, `FoldoutGroup`, `TitleGroup`, `TabGroup`, `ToggleGroup`, `ButtonGroup`, `ShowIfGroup`, and `HideIfGroup`. Fixed `HorizontalGroup` column widths being applied to nested columns with no width of their own.
- Attribute strings starting with `@` compile to delegates. Class-level `[Searchable]` filters the whole Inspector as you type.
- `[Unit]` and the `Units` enum convert between base and display units. Use the badge to switch display units. Fixed a converted `float` showing 44.999999 instead of 45.
- With `DrawMode = AttributedTypesOnly`, plain MonoBehaviour and ScriptableObject Inspectors now apply `UseStandardTextGenerator` too. This prevents Unity 6.3's Advanced Text Generator from dropping Chinese, Japanese, and Korean characters when its font atlas fills up.
- Added `[HorizontalLine]`, `[Blockquote]`, `[TypeInfoBox]`, `[ShowDrawerChain]`, `[HideReferenceObjectPicker]`, `[DisableContextMenu]`, `[HideInInlineEditors]`, `[ShowInInlineEditors]`, `[Tag]`, `[Layer]`, and `[Scene]`.
- `Samples~/Showcase` includes showcase assets and a `KMenuEditorWindow` example. The 12 pages are available in a window and as assets. A prefab demonstrates prefab conditions.
- The attribute reference in `docs/attributes.md` is generated from source.

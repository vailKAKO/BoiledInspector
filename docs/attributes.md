# Attributes

[日本語](attributes.ja.md)

This reference groups BoiledInspector's attributes by what they do.

Browse by purpose:

- [Labels](#labels)
- [Decoration](#decoration)
- [Conditions](#conditions)
- [Conditions by context](#conditions-by-context)
- [Values](#values)
- [Drawing](#drawing)
- [Methods](#methods)
- [Collections](#collections)
- [Choices](#choices)
- [Groups](#groups)
- [Serialization](#serialization)
- [Handing back to Unity](#handing-back-to-unity)
- [Inspector lifetime](#inspector-lifetime)
- [More](#more)
- [Abstract base classes](#abstract-base-classes)

## Labels

### `LabelText`

Changes the member's label.

Changing the label leaves the field name and saved data unchanged.

```csharp
[LabelText("Spawn rate")]
```

### `LabelWidth`

Sets a fixed label width in pixels.

Use it to align label widths for fields shown in the same row.

```csharp
[LabelWidth(140)]
```

### `HideLabel`

Hides the label.

Use it when a heading already names the field. The control remains visible.

```csharp
[HideLabel]
```

### `SuffixLabel`

Adds a small label after the value, for example a unit.

Pass true as the second argument to overlay the suffix. It does not convert the value between units.

```csharp
[SuffixLabel("px", true)]
```

### `PropertyTooltip`

Adds a tooltip to a member other than a serialized field. For fields, use Unity's `[Tooltip]`.

Use it for a short clarification. Hover over the label to read it.

```csharp
[PropertyTooltip("Time between spawns")]
```

## Decoration

### `Title`

Places a heading above the member.

You can show a heading without a rule. To collect multiple fields, use a group attribute.

```csharp
[Title("Spawning", horizontalLine: false)]
```

### `InfoBox`

Shows a message box above the member.

Supply a visibility condition to show the note only when needed, such as when setup is incomplete.

```csharp
[InfoBox("Choose a spawn point.", nameof(NeedsSpawnPoint))]
```

### `GUIColor`

Applies a tint to the member.

It tints the control without changing the field's stored value.

```csharp
[GUIColor(0.8f, 0.5f, 0.2f)]
```

### `PropertySpace`

Adds space above and below the member.

Set spacing before and after separately to separate fields without adding a heading.

```csharp
[PropertySpace(8, 4)]
```

### `Indent`

Indents the member by the specified number of levels.

Use indentation to set a field inward visually without changing the group hierarchy.

```csharp
[Indent(2)]
```

### `PropertyOrder`

Sets display order. Lower numbers appear first. Members without an explicit order count as 0.

Use it to move a field earlier in the Inspector without reordering its declaration.

```csharp
[PropertyOrder(-10)]
```

### `HorizontalLine`

Places a horizontal rule above the member.

Use it to divide adjacent settings. The height is clamped to at least 1.

```csharp
[HorizontalLine(2)]
```

### `Blockquote`

Shows a quote or callout above the member with a colored bar on the left.

Set a short note near a field. Add a visibility condition to show it only when relevant.

```csharp
[Blockquote("Applies to the next wave.")]
```

### `TypeInfoBox`

On a class or struct, places a message box at the top of its Inspector.

Describe a requirement for the whole object on its type rather than on one field.

```csharp
[TypeInfoBox("Settings for enemy waves.")]
```

## Conditions

### `VisibleWhen`

Shows the member when the condition is true. If you supply a comparison value, including `false`, the condition must match it.

Use it to reveal additional fields only when advanced settings are in use. It does not clear their values.

```csharp
[VisibleWhen(nameof(IsAdvanced))]
```

### `EditableWhen`

Allows editing when the condition is true. If you supply a comparison value, including `false`, the condition must match it.

Keep the value visible while preventing edits until the condition is met.

```csharp
[EditableWhen(nameof(CanEdit))]
```

### `ShowIf`

Shows the member only when the condition is met.

Name optionalValue to compare against false. Passing a bare false as the second argument selects animate.

```csharp
[ShowIf(nameof(IsReady), optionalValue: false)]
```

### `HideIf`

Hides the member when the condition is met.

Name optionalValue to hide on a false match. This is separate from setting animate.

```csharp
[HideIf(nameof(IsReady), optionalValue: false)]
```

### `EnableIf`

Allows editing only when the condition is met.

Use it when the field should remain visible but must not be editable until the condition is met.

```csharp
[EnableIf(nameof(IsReady))]
```

### `DisableIf`

Makes the member read-only when the condition is met.

Use it to keep the value visible while the lock is active.

```csharp
[DisableIf(nameof(IsLocked))]
```

### `ReadOnly`

Grays out the member and prevents editing.

It locks the Inspector control, not assignments from C#.

```csharp
[ReadOnly]
```

### `DisableInPlayMode`

Makes the member read-only in Play Mode.

Keep settings readable in Play Mode without allowing changes there.

```csharp
[DisableInPlayMode]
```

### `DisableInEditorMode`

Makes the member read-only outside Play Mode.

Use it for adjustments intended only for Play Mode. The value remains readable outside it.

```csharp
[DisableInEditorMode]
```

### `HideInPlayMode`

Hides the member in Play Mode.

Keep authoring-only fields out of view while playing.

```csharp
[HideInPlayMode]
```

### `HideInEditorMode`

Hides the member outside Play Mode.

Keep values meant to be read during play out of the regular editing view.

```csharp
[HideInEditorMode]
```

## Conditions by context

### `ShowIn`

Shows the member only if all selected objects match the specified prefab kinds.

Use it for fields intended only for variants. Combine multiple kinds with a bitwise OR.

```csharp
[ShowIn(PrefabKind.Variant)]
```

### `HideIn`

Hides the member if any selected object matches the specified prefab kinds.

Use it to hide a field on Prefab assets while keeping it on instances.

```csharp
[HideIn(PrefabKind.PrefabAsset)]
```

### `EnableIn`

Allows editing only if all selected objects match the specified prefab kinds.

Use it for values edited only on the asset; the value remains readable on instances.

```csharp
[EnableIn(PrefabKind.PrefabAsset)]
```

### `DisableIn`

Prevents editing if any selected object matches the specified prefab kinds.

Lock editing on instances. Include the asset flag to lock editing there as well.

```csharp
[DisableIn(PrefabKind.PrefabInstance)]
```

### `DisallowModificationsIn`

Disables editing in the specified prefab contexts and reports existing overrides.

Use it to prevent per-instance editing. It does not remove existing overrides.

```csharp
[DisallowModificationsIn(PrefabKind.PrefabInstance)]
```

### `HideInPrefabAssets`

Hides the member when inspecting a prefab asset from the Project window or in Prefab Mode.

Use it to leave instance-specific fields out of the Prefab asset view.

```csharp
[HideInPrefabAssets]
```

### `HideInPrefabInstances`

Hides the member on prefab instances.

Hide fields managed on the asset from its instance view.

```csharp
[HideInPrefabInstances]
```

### `HideInPrefabs`

Hides the member on both prefab assets and instances.

Use it for fields shown only on non-Prefab scene objects.

```csharp
[HideInPrefabs]
```

### `HideInNonPrefabs`

Hides the member on objects that are neither prefab assets nor prefab instances.

Hide Prefab-specific settings on objects that do not belong to a Prefab.

```csharp
[HideInNonPrefabs]
```

### `DisableInPrefabAssets`

Makes the member read-only on prefab assets.

Allow readers to see the value on an asset without editing it there.

```csharp
[DisableInPrefabAssets]
```

### `DisableInPrefabInstances`

Makes the member read-only on prefab instances.

Keep the asset-defined value readable while preventing edits on its instances.

```csharp
[DisableInPrefabInstances]
```

### `DisableInPrefabs`

Makes the member read-only on both prefab assets and instances.

Use it to lock editing on both Prefab assets and instances.

```csharp
[DisableInPrefabs]
```

### `DisableInNonPrefabs`

Makes the member read-only on objects that are neither prefab assets nor prefab instances.

Lock editing only outside Prefabs while keeping the value visible.

```csharp
[DisableInNonPrefabs]
```

### `EnableGUI`

Enables a control that would normally be grayed out, such as a property without a setter.

Keep a read-only display from being greyed out. This does not add a setter to a getter-only property.

```csharp
[EnableGUI]
```

### `ChildGameObjectsOnly`

Restricts the object field to descendants of the inspected GameObject.

Set IncludeSelf to false to exclude the root itself from the candidates.

```csharp
[ChildGameObjectsOnly(IncludeSelf = false)]
```

### `RequiredListLength`

Shows an error if the list length falls outside the specified range.

Pass a minimum and maximum for a range, or one argument for a fixed length. An out-of-range list shows an error; it is not resized automatically.

```csharp
[RequiredListLength(2, 4)]
```

### `DelayedProperty`

Commits text or numeric input only when you press Enter or move focus out of the field.

In ordinary lists and tables on one selected `ScriptableObject`, this guards `int`, `float`, and `string` inputs against saving to a row that changed during editing. If a field says Not saved, select the row again. Covered fields are read-only when multiple objects are selected.

```csharp
[DelayedProperty]
```

### `Wrap`

Wraps numbers at the ends of a range. For example, 370 becomes 10 in the range (0, 360).

Use it for cyclic values such as angles, where overshoot should wrap around.

```csharp
[Wrap(0, 360)]
```

### `OnInspectorInit`

Runs once when the Inspector is built. On a method, calls that method. On a field or property, runs the specified method or `@` expression.

Attach it directly to the initialization method when using the parameterless form.

```csharp
[OnInspectorInit]
```

### `OnInspectorDispose`

Runs when the Inspector panel detaches. On a method, calls that method. On a field or property, runs the specified method or `@` expression.

Register cleanup for when the Inspector display is disposed, such as when it closes.

```csharp
[OnInspectorDispose]
```

### `OnStateUpdate`

Runs a method or `@` expression about 10 times per second while the member is visible.

Use the callback to update Inspector state, not to replace the game's Update method.

```csharp
[OnStateUpdate(nameof(UpdatePreview))]
```

### `CustomContextMenu`

Adds an item to the member's right-click menu.

Put a common operation in the field's context menu and specify the callback by name.

```csharp
[CustomContextMenu("Reset preview", nameof(ResetPreview))]
```

### `Searchable`

Adds a search field to an Inspector, list, or table and hides members or rows that do not match.

Use search to reach fields without scrolling through a large Inspector.

```csharp
[Searchable]
```

### `EnumPaging`

Adds buttons for moving to the previous or next enum value.

Use it when stepping through enum choices in order. It leaves the enum definition unchanged.

```csharp
[EnumPaging]
```

### `ColorPalette`

Displays selectable color swatches alongside a Color field. Edit the palette in Project Settings > BoiledInspector.

Apply it to a Color field whose common values should be available as swatches.

```csharp
[ColorPalette]
```

### `AssetList`

Lists project assets matching the field type. An object field gets a dropdown; a list gets a checklist of all matching assets.

Use Path to restrict the search. It does not move any assets.

```csharp
[AssetList(Path = "Assets/Items")]
```

### `AssetSelector`

Adds a button beside an object field that opens a searchable list of matching assets.

Add a distinct title when several pickers could be confused with one another.

```csharp
[AssetSelector(DropdownTitle = "Choose an item")]
```

### `CustomValueDrawer`

Uses the class's IMGUI method `T Draw(T value, GUIContent label)` to draw the value. The method returns the edited value.

Name a method to draw a custom control, such as a star rating, in place of the standard field.

```csharp
[CustomValueDrawer(nameof(DrawRating))]
```

### `ShowDrawerChain`

Shows which attributes and drawer are active on the member to help debug layouts.

Use it to diagnose which drawers were selected when several attributes are combined.

```csharp
[ShowDrawerChain]
```

### `DisableContextMenu`

Disables the member's right-click menu.

Suppress the field context menu without using it as an edit lock.

```csharp
[DisableContextMenu]
```

### `HideInInlineEditors`

Hides the member while its object appears inside an `InlineEditor`.

Keep a field in the standalone Inspector but omit it when the object is shown inline.

```csharp
[HideInInlineEditors]
```

### `ShowInInlineEditors`

Shows the member only while its object appears inside an `InlineEditor`.

Use it for a field needed only when the object is displayed inline.

```csharp
[ShowInInlineEditors]
```

### `DisableInInlineEditors`

Disables the member without hiding it while its object appears inside an `InlineEditor`.

Keep a field readable inline while reserving editing for the standalone Inspector.

```csharp
[DisableInInlineEditors]
```

## Values

### `MinValue`

Prevents a number from falling below the minimum.

Set a lower bound for Inspector input. Validate values assigned by runtime code separately.

```csharp
[MinValue(0)]
```

### `MaxValue`

Prevents a number from exceeding the maximum.

Set an upper bound and pair it with MinValue when a lower bound is needed too.

```csharp
[MaxValue(100)]
```

### `Required`

Shows an error if an object reference is missing or a string is empty.

Tell users what is missing in a diagnostic. It does not populate the field for them.

```csharp
[Required("Choose an icon.")]
```

### `ValidateInput`

Shows a message when validation returns false. Set `Condition` to the name of a method that takes the value or to an `@` expression that can read `$value`.

Use $value in an expression to inspect the field. Give a short message explaining how to fix invalid input.

```csharp
[ValidateInput("@$value % 5 == 0", "Use a multiple of five.")]
```

### `OnValueChanged`

Calls a method after a value changes in the Inspector.

Enable includeChildren when edits to nested values should also reach the callback.

```csharp
[OnValueChanged(nameof(RebuildPreview), includeChildren: true)]
```

### `ShowInInspector`

Displays a nonserialized field or a property in the Inspector.

Expose values such as computed results in the Inspector. The attribute alone does not make them persistent.

```csharp
[ShowInInspector]
```

### `Toggle`

Uses a nested object's bool field or property to enable or disable its controls without hiding them.

Use a bool inside the object to switch the settings on or off from the header.

```csharp
[Toggle(nameof(Bonus.active))]
```

### `InlineProperty`

Displays the children of a class or struct in place without a foldout.

Use it for a small group of values you want to edit without expanding a foldout.

```csharp
[InlineProperty]
```

### `DisplayAsString`

Displays the value as plain text.

Show the value as text instead of an input. This suits values such as identifiers that should not be edited.

```csharp
[DisplayAsString(false)]
```

## Drawing

### `PropertyRange`

Displays a numeric slider. Each limit can be a constant, a member, or an `@` expression.

Edit a numeric field with a bounded slider. The bounds can be constants or come from members or expressions on the inspected object.

```csharp
[PropertyRange(0, 10)]
```

### `MinMaxSlider`

Uses two handles to set a Vector2 or Vector2Int range. The lower bound is x and the upper bound is y.

Edit the two components of a `Vector2` or `Vector2Int` as a minimum and maximum pair. Set `ShowFields` to display numeric inputs as well.

```csharp
[MinMaxSlider(0, 20, true)]
```

### `ProgressBar`

Displays a bar that fills as the value rises from the lower to the upper limit. Drag the bar to edit the value.

Display a number as a bar over a specified range and interact with the bar to change it. Mark the field read-only separately if the bar is for display only.

```csharp
[ProgressBar(0, 100)]
```

### `EnumToggleButtons`

Displays a button for each enum value. A `[Flags]` enum supports multiple selections.

Choose an enum value using buttons. A flags enum allows you to select multiple flags.

```csharp
[EnumToggleButtons]
```

### `ToggleLeft`

Places the bool checkbox before its label.

Place a checkbox to the left of a `bool` field’s label. The value behaves as before.

```csharp
[ToggleLeft]
```

### `MultiLineProperty`

Displays a string in a text area with a fixed line count.

Show a multiline text input for a string. The line count sets the display height, not the number of lines the user may enter.

```csharp
[MultiLineProperty(4)]
```

### `FilePath`

Adds a browse button that sets the string to the chosen file path, relative to the project folder by default.

Pick a file from a string field and store its path. Use `Extensions` to specify which extensions the file dialog shows.

```csharp
[FilePath(Extensions = "txt,md")]
```

### `FolderPath`

Adds a browse button that sets the string to the chosen folder path, relative to the project folder by default.

Picking a folder from a string field stores a relative path by default. Set `AbsolutePath` to store an absolute path.

```csharp
[FolderPath]
```

### `InlineButton`

Places a small button after the field to call a method.

Put a button beside a field and run the named method when clicked. Use `ShowIf` to control when the button appears.

```csharp
[InlineButton(nameof(NextName), "Next")]
```

### `AssetsOnly`

Allows only assets in the object field, excluding scene objects.

Restrict an object reference to project assets. Scene instances cannot be assigned.

```csharp
[AssetsOnly]
```

### `SceneObjectsOnly`

Allows only scene objects in the object field, excluding assets.

Restrict an object reference to scene objects. Prefab assets cannot be assigned.

```csharp
[SceneObjectsOnly]
```

### `HideMonoScript`

On a class, hides the Script field at the top of its Inspector.

Apply this to a type to hide the `Script` field in the Inspector. It leaves the underlying script reference unchanged.

```csharp
[HideMonoScript]
```

### `DetailedInfoBox`

Shows a message box that expands when clicked to reveal a longer explanation.

Show a short message with more detail that opens on click. Use `VisibleIf` to control whether the entire message appears.

```csharp
[DetailedInfoBox("操作方法", "項目を選んで保存します。")]
```

### `PreviewField`

Shows a thumbnail beside or below the object field. Choose left, center, or right alignment.

Show a preview beside an object reference field. What appears depends on the preview Unity can provide for the referenced object.

```csharp
[PreviewField(56)]
```

### `InlineEditor`

Displays the referenced object's Inspector below the object field.

Open and edit the referenced object’s Inspector in place. Circular references and excessive nesting do not open.

```csharp
[InlineEditor(Expanded = true)]
```

### `OnCollectionChanged`

Calls a method after list elements are added, removed, or moved in the Inspector.

Call a named method when users add, remove, or reorder items in a supported collection. It does not watch for runtime changes.

```csharp
[OnCollectionChanged(nameof(CountChange))]
```

### `TypeFilter`

Limits the type picker on a `[SerializeReference]` field to the types returned by the specified source.

Limit the types offered for a `[SerializeReference]` field. Provide a member that returns the candidate types.

```csharp
[TypeFilter(nameof(RoundShapes))]
```

### `Unit`

Converts between the stored base unit and the display unit so you can view and edit a number in the display unit.

Display a unit for a numeric value. With separate base and display units, a value stored in meters can be edited in centimeters.

```csharp
[Unit(Units.Meter, Units.Centimeter)]
```

### `HideReferenceObjectPicker`

Hides the type picker row while the `[SerializeReference]` field has a value.

Hide the type picker for an assigned `[SerializeReference]` field. This does not make the assigned object’s values read-only.

```csharp
[HideReferenceObjectPicker]
```

### `Tag`

Displays a string field as Unity's Tag dropdown.

Select a Unity tag in a string field. The field stores the selected tag name.

```csharp
[Tag]
```

### `Layer`

Displays an int field as Unity's Layer dropdown.

Select one Unity layer in an integer field. It stores the layer number, not a `LayerMask`.

```csharp
[Layer]
```

### `Scene`

Lists project scenes in a dropdown. A string stores the scene path or name; an int stores its build index.

Select a scene from a list. A string field stores the asset path; an integer field stores the build index of an enabled scene.

```csharp
[Scene]
```

## Methods

### `Button`

Clicking the button calls the method and displays its return value unless `DrawResult` is false. Set `DirtyOnClick` to false to skip automatic Undo registration and marking the object dirty.

Run the annotated method when its button is clicked. Set the label or height as needed, and use `DrawResult` to control whether the return value appears.

```csharp
[Button("Reset Defaults")]
```

### `OnInspectorGUI`

On a method, calls it as IMGUI in the Inspector. On a field or property, calls the specified methods before and after drawing the member.

Draw custom IMGUI inside the Inspector. Apply the attribute to a drawing method or name methods to draw before or after a field.

```csharp
[OnInspectorGUI]
```

## Collections

### `ListDrawerSettings`

Configures how a list or array appears.

Configure expansion, paging, adding, removing, and reordering for a list. The settings govern editing in the Inspector.

```csharp
[ListDrawerSettings(Expanded = true, NumberOfItemsPerPage = 5)]
```

### `TableList`

Displays a list of classes or structs as a table with one column per member.

Show list or array elements as rows and their fields as columns. Use it to compare or edit elements in a table.

```csharp
[TableList(AlwaysExpanded = true)]
```

### `TableColumnWidth`

Sets the width of a member's column in a `TableList`.

Apply this to an element field in a `TableList` to set its initial column width in pixels and whether the column can be resized.

```csharp
[TableColumnWidth(70, Resizable = false)]
```

### `HideInTables`

Omits the member from the columns of a `TableList`.

Hide a field’s column in a `TableList`. It does not affect drawing outside the table or saving the value.

```csharp
[HideInTables]
```

### `TableMatrix`

Edit rectangular and jagged arrays in a grid. Grids with more than 256 cells show up to 8 columns and 20 rows per page.

Display a supported two-dimensional array as a grid. You can edit cells and set the orientation or row height.

```csharp
[TableMatrix(HorizontalTitle = "Defender", VerticalTitle = "Attacker", RowHeight = 22)]
```

### `DictionaryDrawerSettings`

Configures how a `SerializableDictionary` appears.

Rename key and value headings for a supported dictionary or make it read-only. This attribute alone does not make Unity serialize dictionaries.

```csharp
[DictionaryDrawerSettings(KeyLabel = "Stat", ValueLabel = "Multiplier")]
```

## Choices

### `ValueDropdown`

Lists choices returned by a member or expression. Return values directly or use `ValueDropdownItem` to supply display names. If the source returns more than 100,000 choices, enumeration stops and the picker discards all choices collected so far. Filter the choices at the source. A `/` in a name creates a submenu. Choices nested more than 64 levels deep appear at the top level with their full names. On Unity-serialized lists and arrays, `DrawDropdownForListElements` controls the row picker and `DisableListAddButtonBehaviour` controls the Add picker independently. Combine `AppendNextDrawer` with `DisableGUIInAppendedDrawer` to keep the ordinary field visible but allow edits only through the picker.

Choose a field value from options supplied by a member or expression. Match the options to the field’s type. Use `ValueDropdownItem<T>` to separate the display label from the stored value. Select a single object to use the picker on `[SerializeReference]` fields or to add an item from its choices.

```csharp
[ValueDropdown(nameof(AvailableAbilities))]
```

## Groups

### `HorizontalGroup`

Arranges members side by side.

Place members with the same group path side by side. A width of 0 shares the available space; a width greater than 0 and up to 1 is a fraction of the row; a width greater than 1 is in pixels.

```csharp
[HorizontalGroup("Speed", 0.4f)] public float walk;
[HorizontalGroup("Speed")] public float run;
```

### `VerticalGroup`

Stacks members vertically, for example in one column of a horizontal group.

Stack members that share a path. Nest a path such as `Stats/Left` under a `HorizontalGroup` to stack several fields in one column of the horizontal layout.

```csharp
[HorizontalGroup("Stats"), VerticalGroup("Stats/Left")] public int hp;
[VerticalGroup("Stats/Left")] public int armor;
[VerticalGroup("Stats/Right")] public int attack;
```

### `BoxGroup`

Groups members in a bordered box with a heading.

Frame related members under one heading. Set `showLabel: false` to keep the frame without its heading.

```csharp
[BoxGroup("Combat")] public int hp;
[BoxGroup("Combat")] public int attack;
```

### `FoldoutGroup`

Groups members in a collapsible box.

Collapse settings you rarely need. Pass `true` as the second argument to open the group the first time it is shown.

```csharp
[FoldoutGroup("Advanced", true)] public float friction;
[FoldoutGroup("Advanced")] public float bounce;
```

### `TitleGroup`

Places members under a common heading.

Place members under a shared heading. Supply a second argument when the heading needs a subtitle.

```csharp
[TitleGroup("Rewards", "Granted after a win")] public int gold;
[TitleGroup("Rewards")] public int experience;
```

### `TabGroup`

Organizes members into tabs. Members with the same group path but different tab names share a tab bar.

Members with the same first argument share a tab bar. The second argument names the tab, so you can put an enemy's combat and reward settings on separate tabs.

```csharp
[TabGroup("Enemy", "Combat")] public int hp;
[TabGroup("Enemy", "Rewards")] public int gold;
```

### `ToggleGroup`

Displays a bool member of the same class as a checkbox in the box header. Unchecking it prevents edits to the group.

Use a serialized `bool` field on the same class as the checkbox in the group header. When it is off, the settings remain visible but cannot be edited.

```csharp
[ToggleGroup(nameof(useLimits), "Limits")] public bool useLimits;
[ToggleGroup(nameof(useLimits))] public int maximum;
```

### `ButtonGroup`

Arranges method buttons side by side. Add `Button` to specify a label or height.

Give two or more methods the same group name to put their buttons side by side. Add `Button` to choose a label or height.

```csharp
[ButtonGroup("Tools")] void Refresh() { }
[ButtonGroup("Tools"), Button("Reset")] void ResetValues() { }
```

### `ResponsiveButtonGroup`

Wraps method buttons onto additional lines in a narrow Inspector.

Place buttons with the same group name in a row and wrap them when they run out of room. `MinButtonWidth` sets the width each button needs before wrapping.

```csharp
[ResponsiveButtonGroup("Tools", MinButtonWidth = 110f)] void Import() { }
[ResponsiveButtonGroup("Tools", MinButtonWidth = 110f)] void Export() { }
```

### `ShowIfGroup`

Shows the whole group only when the condition is met.

Show the whole group while its condition holds. Set `Condition` if the group and the condition member have different names; give the other members the same group name.

```csharp
public bool useOverrides;
[ShowIfGroup("Overrides", Condition = nameof(useOverrides))] public float gravity;
[ShowIfGroup("Overrides")] public float drag;
```

### `HideIfGroup`

Hides the whole group when the condition is met.

Hide the whole group while its condition holds. For example, hide the default values while overrides are enabled.

```csharp
public bool useOverrides;
[HideIfGroup("Defaults", Condition = nameof(useOverrides))] public float defaultGravity;
[HideIfGroup("Defaults")] public float defaultDrag;
```

## Serialization

### `KSerializeField`

Saves a `Dictionary`, `HashSet`, tuple, or nullable value that Unity does not serialize without changing its type. Mark the containing MonoBehaviour, ScriptableObject, or `[Serializable]` class `partial`. The source generator adds code that saves the field in the class's `KSerializedData` regardless of its base class. If it cannot do so, Unity objects get a compile error and the Inspector flags fields that will not be saved. Enable Compile-Time Checks in Project Settings > BoiledInspector to report compiler error KI0005 on a Unity-serialized field holding such a class inline. Alternatively, derive from `KSerializedMonoBehaviour` or `KSerializedScriptableObject`, or call `KSerialization` directly. Pair this attribute with `[NonSerialized]`. If Unity also saves the field, it is stored twice and BoiledInspector's copy takes precedence because it loads last. BoiledInspector always draws this field, ignoring `[DrawWithUnity]`.

Save types such as `Dictionary` that Unity cannot serialize directly, without changing their type. Place the example in a `partial` `MonoBehaviour` and use `[NonSerialized]` to avoid saving the field twice. Use Unity serialization for values inherited by production prefabs or variants.

```csharp
[KSerializeField, System.NonSerialized]
public System.Collections.Generic.Dictionary<string, int> prices = new();
```

### `ExperimentalPrefabSerialization`

Try the experimental prefab storage format on the annotated class.

This attribute does not convert existing data. Back up your project and try it in a copy. Do not use it with production data.

### `ShowSerializedData`

Shows the JSON and object references in the type's `KSerializedData` as read-only data at the bottom of the Inspector.

Show the saved JSON and Unity object references in a read-only section at the bottom of the Inspector. Mark the class whose saved data you want to inspect.

```csharp
[ShowSerializedData]
public sealed class Catalog : KSerializedScriptableObject
{
    [KSerializeField, System.NonSerialized]
    public System.Collections.Generic.Dictionary<string, int> prices = new();
}
```

## Handing back to Unity

### `DrawWithUnity`

Uses Unity's default Inspector or property field instead of BoiledInspector attributes. On members, this applies only to those Unity serializes. BoiledInspector still draws every `[KSerializeField]` field.

On a class, use Unity's default Inspector. On a field, use its standard control instead. The field-level option applies to Unity-serialized fields and does not change how `[KSerializeField]` is drawn.

```csharp
[DrawWithUnity, UnityEngine.Range(0f, 1f)] public float volume;
```

## Inspector lifetime

### `OnInspectorDestroy`

Calls a parameterless method on the inspected object when its BoiledInspectorEditor is destroyed, independently of panel detachment.

Call a parameterless method on the inspected object when the BoiledInspector editor is destroyed. Panel detachment is separate, and closing the window may not call this method immediately.

```csharp
[OnInspectorDestroy] void ReleasePreview() { }
```

## More

### `OnInspectorDisable`

Calls a parameterless method on the inspected object when its BoiledInspectorEditor is disabled, independently of panel detachment.

Call a parameterless method on the inspected object when the BoiledInspector editor is disabled. Use it to clean up temporary Inspector state such as a preview. It does not watch for a GameObject being disabled.

```csharp
[OnInspectorDisable] void StopPreview() { }
```

### `RequiredIn`

Reports missing serialized values in the specified prefab contexts.

Show an error when a serialized string or reference is empty on an object of the selected prefab kind. In a multi-object selection, the message also counts how many matching objects have no value.

```csharp
[RequiredIn(PrefabKind.PrefabAsset)] public UnityEngine.GameObject muzzle;
```

## Abstract base classes

### `BoiledInspector`

The common abstract base class for BoiledInspector attributes.

Do not apply this class directly to a component or field.

### `Condition`

The abstract base class for attributes that control visibility or editability.

Do not apply it directly. Choose a concrete attribute, such as VisibleWhen or EditableWhen.

### `PropertyGroup`

The abstract base class for attributes that organize fields in groups.

Do not apply it directly. Choose a concrete layout attribute, such as HorizontalGroup or BoxGroup.

115 regular attributes, 1 experimental attribute, and 3 abstract base classes.

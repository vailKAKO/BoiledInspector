# Showcase

[日本語](showcase.ja.md)

These screenshots show the Showcase sample in the dark editor theme on Unity 6000.3 for macOS. The sample’s `Data` folder holds the page assets. See each page’s source code for the implementation.

## The Showcase Window

Choose `Tools > BoiledInspector > Samples > Showcase Window` to open a `KMenuEditorWindow`. Select a page in the searchable tree on the left to display it on the right.

![The Showcase Window with 07 Tables selected](images/showcase/showcase-window.png)

## The pages

Each heading names the attributes used in the fields below it. The screenshots show each page from top to bottom.

### 01 Labels and decoration

`LabelText` `LabelWidth` `HideLabel` `SuffixLabel` `PropertyTooltip` `Title` `InfoBox` `DetailedInfoBox` `Blockquote` `HorizontalLine` `GUIColor` `PropertySpace` `Indent` `PropertyOrder` `ShowDrawerChain` `TypeInfoBox`

![Showcase page: 01 Labels and decoration](images/showcase/01-labels-and-decoration.png)

### 02 Conditions

`ShowIf` `HideIf` `EnableIf` `DisableIf` `ReadOnly`, their Play and Edit mode variants, `ShowIfGroup`, and `HideIfGroup`. The sample code also uses `VisibleWhen` and `EditableWhen`.

![Showcase page: 02 Conditions](images/showcase/02-conditions.png)

### 03 Values

`MinValue` `MaxValue` `Wrap` `Required` `ValidateInput` `OnValueChanged` `DelayedProperty` `ShowInInspector` `EnableGUI` `DisplayAsString` `InlineProperty`

![Showcase page: 03 Values](images/showcase/03-values.png)

### 04 Drawers

`PropertyRange` `MinMaxSlider` `ProgressBar` `EnumToggleButtons` `EnumPaging` `ToggleLeft` `MultiLineProperty` `FilePath` `FolderPath` `InlineButton` `Unit` `Tag` `Layer` `Scene` `ColorPalette` `ValueDropdown` `CustomValueDrawer` `DrawWithUnity`. The page itself uses `Searchable` and `HideMonoScript`.

![Showcase page: 04 Drawers](images/showcase/04-drawers.png)

### 05 Groups

`BoxGroup` `FoldoutGroup` `TitleGroup` `HorizontalGroup` `VerticalGroup` `TabGroup` `ToggleGroup` `ButtonGroup` `ResponsiveButtonGroup`. Examples include nesting groups by path and applying a group to a class. The sample code also shows `Toggle`.

![Showcase page: 05 Groups](images/showcase/05-groups.png)

### 06 Lists

`ListDrawerSettings` controls the size field, row backgrounds, border, row selection, and reordering animation. Try `RequiredListLength`, `Searchable`, `OnCollectionChanged` with `CollectionChangeInfo`, and nested lists.

![Showcase page: 06 Lists](images/showcase/06-lists.png)

### 07 Tables

`TableList` `TableColumnWidth` `HideInTables` `TableMatrix` `DictionaryDrawerSettings` `SerializableDictionary` `SerializableHashSet` `SerializableNullable` `SerializableTuple`

![Showcase page: 07 Tables](images/showcase/07-tables.png)

### 08 Buttons and callbacks

`Button`, including a method that takes a class as an argument, plus `OnInspectorGUI` `OnInspectorInit` `OnInspectorDispose` `OnInspectorDestroy` `OnStateUpdate` `CustomContextMenu` `DisableContextMenu` `KGUI`. The sample code also includes `OnInspectorDisable`.

![Showcase page: 08 Buttons and callbacks](images/showcase/08-buttons-and-callbacks.png)

### 09 Expressions

Expressions starting with `@` in messages, conditions, limits, colors, validation, and lists. Examples also use `$value` and `$index`.

![Showcase page: 09 Expressions](images/showcase/09-expressions.png)

### 10 References

`[SerializeReference]` with `TypeFilter` and `HideReferenceObjectPicker`; `PreviewField` beside or below a field; `AssetsOnly` `SceneObjectsOnly` `AssetSelector` `AssetList` `InlineEditor` `HideInInlineEditors` `ShowInInlineEditors` `DisableInInlineEditors`.

![Showcase page: 10 References](images/showcase/10-references.png)

### 11 Extending

Define your own attributes with `AttributeDrawer<T>` and `AttributeDecorator<T>`, and set their `Order`. Use `AttributeGroupDrawer<T>` for custom groups.

![Showcase page: 11 Extending](images/showcase/11-extending.png)

### 12 Serialization

`KSerializeField` and `ShowSerializedData` on a `KSerializedScriptableObject` show how to save dictionaries, sets, tuples, nullable values, and nested combinations without changing their types. A `partial` class example keeps its original base class. All foldouts are open in this screenshot.

![Showcase page: 12 Serialization](images/showcase/12-serialization.png)

### Example - Game Config

A game settings asset with tabs, units, a progress bar, enum buttons, and a search box.

![Showcase page: Example - Game Config](images/showcase/example-game-config.png)

## The Hierarchy

Enable headers and separators, tree lines, row dividers and shading, active toggles, and component icons in `Project Settings > BoiledInspector`. All are off by default. We used `GameObject > BoiledInspector > Header` and `Separator` to create the headers and separators in this screenshot. The objects under them are ordinary children.

![The Hierarchy window with decorations enabled](images/showcase/hierarchy.png)

## Close-ups

07: A table with a slider in a cell and a paged table with a search box.

![07: A table with a slider in a cell and a paged table with a search box.](images/showcase/07-tables-crop.png)

05: Box, foldout, title, horizontal, tab, toggle, and nested groups.

![05: Box, foldout, title, horizontal, tab, toggle, and nested groups.](images/showcase/05-groups-crop.png)

02: Visible, hidden, disabled, and read-only fields.

![02: Visible, hidden, disabled, and read-only fields.](images/showcase/02-conditions-crop.png)

03: `Required` and `ValidateInput` messages.

![03: `Required` and `ValidateInput` messages.](images/showcase/03-validation-crop.png)

04: Sliders, progress bars, enum buttons, and paging.

![04: Sliders, progress bars, enum buttons, and paging.](images/showcase/04-drawers-crop.png)

04: Units and the tag, layer, scene, and color pickers.

![04: Units and the tag, layer, scene, and color pickers.](images/showcase/04-pickers-crop.png)

06: Row selection and the resulting selection report.

![06: Row selection and the resulting selection report.](images/showcase/06-lists-crop.png)

06: Row colors, a custom add action, and a list inside each element.

![06: Row colors, a custom add action, and a list inside each element.](images/showcase/06-nested-list-crop.png)

08: Buttons with different sizes and colors, including buttons with class parameters.

![08: Buttons with different sizes and colors, including buttons with class parameters.](images/showcase/08-buttons-crop.png)

12: Dictionaries, sets, and nested collections saved with `KSerializeField`.

![12: Dictionaries, sets, and nested collections saved with `KSerializeField`.](images/showcase/12-serialization-crop.png)

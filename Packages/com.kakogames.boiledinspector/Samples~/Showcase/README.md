# BoiledInspector Showcase

[日本語](README.ja.md)

The sample covers all 115 attributes across 12 attribute pages, two examples, and a prefab.

## Looking at it

- Choose `Tools > BoiledInspector > Samples > Showcase Window` to open all pages in one window. Search the tree on the left and select a page to see it on the right.
- The assets in `Data/` are the same pages. Select one in the Project window to see it in the Inspector, just as you would with your own types.
- Use `Data/Showcase Behaviour.prefab` to compare how the same component appears in different contexts. Open the prefab, then drag it into a scene and compare the two Inspectors.

Choose `Tools > BoiledInspector > Samples > Create Showcase Assets` to create any assets missing from `Data/`. To reset a page, delete its asset and run this command.

## The pages

| Page | Shows |
| --- | --- |
| 01 Labels and decoration | `LabelText` `LabelWidth` `HideLabel` `SuffixLabel` `PropertyTooltip` `Title` `InfoBox` `DetailedInfoBox` `Blockquote` `HorizontalLine` `GUIColor` `PropertySpace` `Indent` `PropertyOrder` `ShowDrawerChain` `TypeInfoBox` |
| 02 Conditions | `ShowIf` `HideIf` `EnableIf` `DisableIf` `ReadOnly`, their Play and Edit mode variants, `ShowIfGroup`, and `HideIfGroup`. The sample code also uses `VisibleWhen` and `EditableWhen`. |
| 03 Values | `MinValue` `MaxValue` `Wrap` `Required` `ValidateInput` `OnValueChanged` `DelayedProperty` `ShowInInspector` `EnableGUI` `DisplayAsString` `InlineProperty` |
| 04 Drawers | `PropertyRange` `MinMaxSlider` `ProgressBar` `EnumToggleButtons` `EnumPaging` `ToggleLeft` `MultiLineProperty` `FilePath` `FolderPath` `InlineButton` `Unit` `Tag` `Layer` `Scene` `ColorPalette` `ValueDropdown` `CustomValueDrawer` `DrawWithUnity`. The page itself uses `Searchable` and `HideMonoScript`. |
| 05 Groups | `BoxGroup` `FoldoutGroup` `TitleGroup` `HorizontalGroup` `VerticalGroup` `TabGroup` `ToggleGroup` `ButtonGroup` `ResponsiveButtonGroup`. Examples include nesting groups by path and applying a group to a class. The sample code also shows `Toggle`. |
| 06 Lists | `ListDrawerSettings` controls the size field, row backgrounds, border, row selection, and reordering animation. Try `RequiredListLength`, `Searchable`, `OnCollectionChanged` with `CollectionChangeInfo`, and nested lists. |
| 07 Tables | `TableList` `TableColumnWidth` `HideInTables` `TableMatrix` `DictionaryDrawerSettings` `SerializableDictionary` `SerializableHashSet` `SerializableNullable` `SerializableTuple` |
| 08 Buttons and callbacks | `Button`, including a method that takes a class as an argument, plus `OnInspectorGUI` `OnInspectorInit` `OnInspectorDispose` `OnInspectorDestroy` `OnStateUpdate` `CustomContextMenu` `DisableContextMenu` `KGUI`. The sample code also includes `OnInspectorDisable`. |
| 09 Expressions | Expressions starting with `@` in messages, conditions, limits, colors, validation, and lists. Examples also use `$value` and `$index`. |
| 10 References | `[SerializeReference]` with `TypeFilter` and `HideReferenceObjectPicker`; `PreviewField` beside or below a field; `AssetsOnly` `SceneObjectsOnly` `AssetSelector` `AssetList` `InlineEditor` `HideInInlineEditors` `ShowInInlineEditors` `DisableInInlineEditors`. |
| 11 Extending | Define your own attributes with `AttributeDrawer<T>` and `AttributeDecorator<T>`, and set their `Order`. Use `AttributeGroupDrawer<T>` for custom groups. |
| 12 Serialization | `KSerializeField` and `ShowSerializedData` on a `KSerializedScriptableObject` show how to save dictionaries, sets, tuples, nullable values, and nested combinations without changing their types. A `partial` class example keeps its original base class. |
| Showcase Behaviour (prefab) | Eight prefab conditions including `HideInPrefabAssets`, plus `ShowIn` `HideIn` `EnableIn` `DisableIn`, `RequiredIn`, `DisallowModificationsIn`, and `ChildGameObjectsOnly`. |

See `Pages/<name>.cs` for each page's code.

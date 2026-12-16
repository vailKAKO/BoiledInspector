# BoiledInspector

<!-- brand-header -->
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/branding/readme-header-dark.svg">
  <img src="docs/assets/branding/readme-header-light.svg" alt="" width="800" height="240">
</picture>
<!-- /brand-header -->

[![License: MIT](Packages/com.kakogames.boiledinspector/Documentation~/images/license-mit.svg)](LICENSE)

[日本語](README.ja.md)

[Documentation](https://vailkako.github.io/BoiledInspector/)

BoiledInspector is a free, MIT-licensed Inspector extension for Unity.

Use attributes on fields and methods to set visibility conditions, add buttons, group related settings, and build tables and searchable dropdowns. BoiledInspector draws the Inspector with UI Toolkit, so you don't need a custom editor.

```csharp
using BoiledInspector;
using UnityEngine;

public class Enemy : MonoBehaviour
{
    [Title("Stats")]
    [LabelText("Hit points")] [MinValue(1)]
    public int hp = 10;

    public bool ranged;

    [ShowIf(nameof(ranged))]
    public float range = 5f;

    [HorizontalGroup("Speed")] public float walk = 2f;
    [HorizontalGroup("Speed")] public float run = 5f;

    [Button]
    void Heal() => hp = 10;
}
```

![Enemy in the Unity Inspector. In the example on the right, Ranged is checked and the Range field is visible.](Packages/com.kakogames.boiledinspector/Documentation~/images/enemy-inspector.png)

## Why

- UI Toolkit retains the visual tree, which reduces repaint work compared with IMGUI. BoiledInspector builds what fits on screen first and waits to build the contents of a foldout until you open it. Number fields, text fields, and table cells start as lightweight stand-ins. They become input controls when the pointer or keyboard focus reaches them. See [Performance](#performance).
- By default, BoiledInspector draws only types that use its attributes. Other types keep Unity's standard Inspector.
- Custom editors take precedence. BoiledInspector uses Unity's `PropertyField` for PropertyDrawers, `[Range]`, `[Header]`, `[Tooltip]`, prefab override indicators, and multi-object editing.
- `[Conditional("UNITY_EDITOR")]` excludes Inspector display attributes from player builds. `[KSerializeField]` stays in the build so the player can load saved values.
- BoiledInspector is an independent implementation released under the MIT license.

## Performance

We compared three inspectors displaying the same 240 fields, with all fields visible. We ran 100 independent Unity launches. Times are in milliseconds. Lower is better.

Unity 6000.3.11f1, Apple M2 Max, a development build of BoiledInspector 0.1.

<!-- charts -->
Bars show medians. Whiskers show the 10th to 90th percentiles (P10–P90).

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/benchmark-first-show-dark.svg">
  <img src="docs/images/benchmark-first-show-light.svg" alt="Open after warmup (ms). See the table for each median." width="560">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/benchmark-repaint-dark.svg">
  <img src="docs/images/benchmark-repaint-light.svg" alt="One repaint (ms). See the table for each median." width="560">
</picture>
<!-- /charts -->

<!-- timings -->
| Fixture | Inspector | Open after warmup (ms) | One repaint (ms) | First draw · fixture measured first (ms) | First draw · fixture measured second (ms) |
| --- | --- | ---: | ---: | ---: | ---: |
| All 240 fields shown | BoiledInspector | 20.28 | 0.39 | 105.34 | 21.79 |
| All 240 fields shown | Paid asset | 42.90 | 7.70 | 242.02 | 44.77 |
| All 240 fields shown | Open-source | 139.02 | 1.28 | 230.41 | 148.53 |
<!-- /timings -->

We measured BoiledInspector’s offscreen build and periodic condition checks separately. Display time runs from inspector creation through synchronous painting in a Unity batch-mode utility window. It does not measure time to the display, input latency or FPS. [Method and ranges](docs/benchmark.md)

## What it looks like

<!-- gallery -->
These screenshots use the Unity Editor's dark theme. Select an image to see the full page.

<a href="docs/showcase.md"><img src="docs/images/showcase/showcase-window.png" alt="The Showcase Window: a page tree on the left and the tables page on the right"></a>

<table>
<tr>
<td valign="top"><a href="docs/showcase.md#07-tables"><img src="docs/images/showcase/07-tables-crop.png" width="380" alt="Table of enemies and a paged shop table"></a><br>Tables: <code>TableList</code> with a slider as a cell, pages and a search box, <code>TableMatrix</code>.</td>
<td valign="top"><a href="docs/showcase.md#05-groups"><img src="docs/images/showcase/05-groups-crop.png" width="380" alt="Box, foldout, title, horizontal, tab and toggle groups"></a><br>Groups: <code>BoxGroup</code>, <code>FoldoutGroup</code>, <code>TitleGroup</code>, <code>HorizontalGroup</code>, <code>TabGroup</code>, <code>ToggleGroup</code>, nested by path.</td>
</tr>
<tr>
<td valign="top"><a href="docs/showcase.md#02-conditions"><img src="docs/images/showcase/02-conditions-crop.png" width="380" alt="Fields shown, hidden and disabled by conditions"></a><br>Conditions: <code>ShowIf</code>, <code>HideIf</code>, <code>EnableIf</code>, <code>DisableIf</code>, <code>ReadOnly</code> and the play-mode variants.</td>
<td valign="top"><a href="docs/showcase.md#03-values"><img src="docs/images/showcase/03-validation-crop.png" width="380" alt="Error and warning messages above fields"></a><br>Validation: <code>Required</code> and <code>ValidateInput</code> put a message above the field.</td>
</tr>
<tr>
<td valign="top"><a href="docs/showcase.md#04-drawers"><img src="docs/images/showcase/04-drawers-crop.png" width="380" alt="Sliders, progress bars and enum buttons"></a><br>Drawers: <code>PropertyRange</code>, <code>MinMaxSlider</code>, <code>ProgressBar</code>, <code>EnumToggleButtons</code>, <code>EnumPaging</code>.</td>
<td valign="top"><a href="docs/showcase.md#06-lists"><img src="docs/images/showcase/06-nested-list-crop.png" width="380" alt="A list of waves with a list inside each element"></a><br>Lists: <code>ListDrawerSettings</code> with row colours, a custom add button and a list inside each element.</td>
</tr>
<tr>
<td valign="top"><a href="docs/showcase.md#08-buttons-and-callbacks"><img src="docs/images/showcase/08-buttons-crop.png" width="380" alt="Buttons of several sizes and with parameters"></a><br>Buttons: <code>Button</code> with a size, a tint, parameters, or a class as its parameter.</td>
<td valign="top"><a href="docs/showcase.md#12-serialization"><img src="docs/images/showcase/12-serialization-crop.png" width="380" alt="Dictionaries, sets and nested collections saved with KSerializeField"></a><br>Serialization: <code>KSerializeField</code> saves dictionaries, sets and nested collections without changing their type, in any <code>partial</code> class whatever its base class.</td>
</tr>
<tr>
<td valign="top"><a href="docs/showcase.md#the-hierarchy"><img src="docs/images/showcase/hierarchy.png" width="226" alt="Hierarchy with coloured headers, separators, component icons and tree lines"></a></td>
<td valign="top">In <i>Project Settings &gt; BoiledInspector</i>, turn on colored Hierarchy headers and separators, component icons, tree lines, row dividers, and alternating backgrounds individually. You can exclude header and separator objects from builds.</td>
</tr>
</table>
<!-- /gallery -->

The [showcase gallery](docs/showcase.md) includes full pages, the Showcase Window, and Hierarchy examples.

## Requirements

BoiledInspector requires Unity 2022.3.62f1 or later. On macOS, we tested selected stable releases from each Unity series from 2022.3 through Unity 6.7. We did not test every patch release or other operating systems.

Tested editors: `2022.3.62f1`, `2022.3.62f3`, `2023.1.22f1`, `2023.2.22f1`, `6000.0.85f2`, `6000.1.17f1`, `6000.2.15f1`, `6000.3.30f1`, `6000.4.12f1`, `6000.5.11f1`, `6000.6.12f1`, `6000.7.0f1`.

<a id="install"></a>

## Installation

In Package Manager, choose **Add package from git URL** and enter:

```
https://github.com/vailKAKO/BoiledInspector.git?path=/Packages/com.kakogames.boiledinspector
```

## See it

[See the editor screenshots from five minigames](docs/minigame-use-cases.md).

Import BoiledInspector’s **Showcase** sample from Package Manager and choose **Tools > BoiledInspector > Samples > Showcase Window**. The 12 pages show how to use the attributes. Each page’s source code is a working example. Use `Data/Showcase Behaviour.prefab` in the sample to compare prefab contexts.

## Attributes

The [attribute reference](docs/attributes.md) explains what each attribute does and how to use it. Here are some common ones.

| Area | Attributes |
| --- | --- |
| Labels | `LabelText` `LabelWidth` `HideLabel` `SuffixLabel` `PropertyTooltip` |
| Decoration | `Title` `HorizontalLine` `Blockquote` `InfoBox` `DetailedInfoBox` `TypeInfoBox` `GUIColor` `PropertySpace` `Indent` `PropertyOrder` `HideMonoScript` `ShowDrawerChain` |
| Conditions | `VisibleWhen` `EditableWhen` `ShowIf` `HideIf` `EnableIf` `DisableIf` `ReadOnly` `EnableGUI` `DisableContextMenu`, and by play mode (`HideInPlayMode` ...), inline editor (`HideInInlineEditors`, `ShowInInlineEditors`, `DisableInInlineEditors`) or prefab context (`HideInPrefabAssets` `DisableInPrefabInstances` ...) |
| Values | `MinValue` `MaxValue` `Wrap` `Required` `RequiredListLength` `ValidateInput` `OnValueChanged` `DelayedProperty` `ShowInInspector` `InlineProperty` `DisplayAsString` |
| Drawing | `PropertyRange` `MinMaxSlider` `ProgressBar` `Unit` `Tag` `Layer` `Scene` `EnumToggleButtons` `EnumPaging` `ToggleLeft` `MultiLineProperty` `ColorPalette` `FilePath` `FolderPath` `InlineButton` `CustomValueDrawer` |
| Objects | `PreviewField` `InlineEditor` `AssetsOnly` `SceneObjectsOnly` `ChildGameObjectsOnly` `AssetList` `AssetSelector`; a type picker on `[SerializeReference]` fields, with `TypeFilter` and `HideReferenceObjectPicker` |
| Methods | `Button` (with parameters) `OnInspectorGUI` `OnInspectorInit` `OnInspectorDispose` `OnStateUpdate` `CustomContextMenu` |
| Collections | `ListDrawerSettings` `TableList` (with resizable columns) `TableColumnWidth` `HideInTables` `TableMatrix` `Searchable` (on classes, lists and tables) `OnCollectionChanged` `DictionaryDrawerSettings` |
| Choices | `ValueDropdown` (+ `ValueDropdownItem<T>`, `ValueDropdownList<T>`) |
| Groups | `HorizontalGroup` `VerticalGroup` `BoxGroup` `FoldoutGroup` `TitleGroup` `TabGroup` `ToggleGroup` `ButtonGroup` `ResponsiveButtonGroup` `ShowIfGroup` `HideIfGroup` |

### Strings that are evaluated

For a condition, a source of choices, or a callback, supply one of these strings:

- A member name: a field, property, or method in the same class as the annotated member (`"isBoss"`, `nameof(GetKeys)`).
- A C# expression starting with `@`: `"@kind == Kind.Boss || hp > 100"`, `"@MyData.GetAllKeys()"`, `"@Settings.instance.showAdvanced"`.

In an expression, `$value` is the member's value, `$index` is the index of the enclosing list element, and `$root` is the inspected object. BoiledInspector parses each expression once per type and compiles it to a delegate. If an expression is invalid, the error appears on the affected member.

### Groups

Specify a group by its path. For example, `"A/B"` refers to group `B` inside group `A`.

```csharp
[HorizontalGroup("Split", Width = 0.5f)] [BoxGroup("Split/Left")]  public int a;
[HorizontalGroup("Split", Width = 0.5f)] [BoxGroup("Split/Right")] public int b;
```

### Values Unity does not serialize

To observe runtime state in Play mode, put `[ShowInInspector]` on a property or a non-serialized field. The Inspector reads the current value from the object. Individual values get an input field. Expand objects, lists, sets, and dictionaries to see their members or entries. Use `[TableMatrix]` to edit two-dimensional and jagged arrays as grids.

### Saving what Unity does not serialize

> In 0.1, use Unity serialization for values inherited by production prefabs or Prefab Variants. Do not use `[ExperimentalPrefabSerialization]` with production data. Existing `[KSerializeField]` data is not converted automatically, and migrating Prefab Variants that use the old format is not supported. To try editing a prefab that inherits values stored in the old format, back up your project and work in a copy.

Use `[KSerializeField]` to save a field Unity doesn't serialize, such as a `Dictionary`, a `HashSet`, a tuple, or a nullable value, without changing its type. Mark the class `partial` so the source generator can add the save code. You can keep your existing base class.

```csharp
public partial class Enemy : SomeOtherBase
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot = new();
}
```

If the generator can't add the code to a `MonoBehaviour` or `ScriptableObject`, a compile error points out where to add `partial`. For a `[Serializable]` class, the Inspector reports fields that won't be saved.

Enable *Project Settings > BoiledInspector > Compile-Time Checks* to catch the latter case as a compile error (KI0005). The check is off by default because Roslyn analyzers add to compile time. If you use an asmdef, add `BoiledInspector.CompileChecks` to its references.

### Serializable collections and optional values

Unity saves the following types:

- `SerializableDictionary<TKey, TValue>` uses a two-column table and warns about duplicate keys.
- `SerializableHashSet<T>` uses a list and warns about duplicate values.
- `SerializableNullable<T>` places a checkbox and a value on the same row.

```csharp
public SerializableDictionary<string, int> prices = new();
public SerializableHashSet<string> traits = new();
public SerializableNullable<float> overrideGravity = new(9.81f);
```

### Your own attributes

Derive from `AttributeDrawer<TAttribute>` to change how the value of an annotated member is drawn. Use `AttributeDecorator<TAttribute>` to add elements or rules without replacing the field. BoiledInspector finds these classes automatically.

```csharp
public sealed class StarsDrawer : AttributeDrawer<StarsAttribute>
{
    public override VisualElement CreateElement(InspectorMember member)
    {
        var row = member.CreateRow(out var body);
        for (var i = 1; i <= Attribute.Max; i++)
        {
            var value = i;
            body.Add(new Button(() => member.SetValue(value)) { text = "*" });
        }

        return row;
    }
}
```

[Preview bulk edits before applying them](Packages/com.kakogames.boiledinspector/Documentation~/serialized-edit-preview.md)

### Editor windows

- Derive from `KEditorWindow` instead of `EditorWindow` to build the window from its own fields and `[Button]` methods.
- Derive from `KMenuEditorWindow` for a searchable tree on the left and an Inspector for the selected Unity asset or plain C# object on the right.

### Changing attributes from code

To apply a rule across multiple fields, derive from `AttributeProcessor<T>` in an editor assembly. You can add attributes to a type's members or replace existing ones.

### IMGUI inside the inspector

`[OnInspectorGUI]` methods and list callbacks (`OnTitleBarGUI`, `OnBeginListElementGUI`, `OnEndListElementGUI`) run in IMGUI. Use `KGUI.BeginBox("Title")` / `KGUI.EndBox()` and `KGUI.Title(...)` to match the rest of the Inspector.

## Settings

Change settings in *Project Settings > BoiledInspector* or through `BoiledInspectorSettings.instance` in code. The settings are saved in `ProjectSettings/BoiledInspectorSettings.asset`.

- `DrawMode`: By default, only types with attributes use BoiledInspector. You can include all MonoBehaviour and ScriptableObject types without custom editors.
- `ListItemsPerPage`: The number of entries per page in lists and tables. Defaults to 15.
- `UseLightFields`: On by default. Numbers, text, enums, and checkboxes start as lightweight stand-ins and switch to Unity's input controls on pointer or keyboard focus. Turn this off to create every input control up front.
- `UseStandardTextGenerator`: On by default. The Unity 6.3 Editor can fill its font atlas after about 100 distinct glyphs and fail to draw subsequent characters. This is particularly common with Japanese text, so BoiledInspector uses the standard text generator for its elements. Turn it off if you need complex text shaping.

## Migrating from another attribute-driven inspector

Attributes with the same name can differ in their arguments or how they store data. Try one component first. The [migration guide](docs/migrating.md) includes steps and code examples.

## License

MIT. See [LICENSE](LICENSE).

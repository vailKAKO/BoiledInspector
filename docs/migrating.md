[日本語](migrating.ja.md)

# Migrate to BoiledInspector

BoiledInspector is a free, MIT-licensed Unity 6 Inspector extension. Attributes control when fields appear and let you add buttons, groups, tables, and searchable dropdowns.

BoiledInspector supports migration from Odin.

## Try one component first

1. Back up your code and data, then [install BoiledInspector](https://github.com/vailKAKO/BoiledInspector/blob/main/README.md#installation) in a copy of your project.
2. In the script you want to try, replace the old namespace import with `using BoiledInspector;`. Check the attributes and arguments you use against the [attribute reference](attributes.md).
3. Open the component in Unity. Change the conditions and check which fields appear and can be edited. Try the buttons and dropdowns. Check that they write the intended values and that Undo reverses the changes you expect it to.

The table covers specific behavior checked in BoiledInspector. Attributes with the same name can still differ in their arguments or behavior.

| Attribute | Behavior checked in BoiledInspector |
| --- | --- |
| `ShowIf` / `HideIf` | Show or hide a member based on a condition. They accept an animation setting, but visibility changes immediately. If both are present, the member appears only when both allow it. |
| `Button` | Clicking the button calls the method. Set `DrawResult = false` to hide the return value. Set `DirtyOnClick = false` to skip automatic Undo registration and marking the object dirty. |
| `ValueDropdown` | On Unity-serialized lists and arrays, the row picker and the Add button's picker can be configured separately. `OnlyChangeValueOnConfirm` applies the choice once at confirmation, and you can set a minimum popup size. `CopyValues` and `DoubleClickToConfirm` are not supported. |
| `RequiredIn` / `DisallowModificationsIn` | Detect missing values and prevent editing in specified prefab contexts. Existing overrides produce a diagnostic and keep their values. |

## Set visibility and editability

Keep using `ShowIf` and `EnableIf` when they match your existing declarations. In new code, use `VisibleWhen` to say when a field appears and `EditableWhen` to say when it can be edited. Both fields below appear when `advanced` is on and can be edited when `locked` is off.

```csharp
[ShowIf(nameof(advanced)), EnableIf(nameof(locked), optionalValue: false)]
public float speed;

[VisibleWhen(nameof(advanced)), EditableWhen(nameof(locked), false)]
public float acceleration;
```

In `[ShowIf(nameof(ready), false)]`, `false` is the animation setting. The field still appears when `ready` is `true`. To compare against `false`, write `[ShowIf(nameof(ready), optionalValue: false)]`. The same argument rules apply to `HideIf`.

If you used a positional `bool` as a comparison value in an earlier BoiledInspector build, add `optionalValue:` before recompiling. An untyped `default` in the second position also binds to the animation setting. To compare against `null`, use `optionalValue: null`. Put an enum value in the second position to compare against it. You can still specify animation in the third position, as in `[HideIf(nameof(mode), Mode.Auto, false)]`.

With `VisibleWhen` and `EditableWhen`, the second argument is always the comparison value. `[VisibleWhen(nameof(ready), false)]` shows the field when `ready` is `false`. You can also spell it out as `expectedValue: false`.

Both styles accept expressions that start with `@`. If you combine attributes, all visibility conditions must be met for a field to appear, and all editing conditions must be met for it to be editable. These conditions cannot override `ReadOnly`.

## Saved data and custom drawing

BoiledInspector does not automatically convert data saved by another serializer. Keep the original data and check that you can save the values again after migrating.

Existing `[KSerializeField]` data in prefabs is not converted to the new format automatically. Migrating Prefab Variants that use the old format is not supported. If you want to try a prefab that inherits values stored in the old format, back up your project and work in a copy. The `[ExperimentalPrefabSerialization]` attribute lets you try the new storage format. Adding it does not convert existing data. Do not use it for production data.

`[KSerializeField]` uses the old format by default, even in newly created prefabs. In the 0.1 series, use Unity's built-in serialization, not `[KSerializeField]`, for values that must be inherited in production prefabs or Prefab Variants.

- Use `[KSerializeField]` to save dictionaries (`Dictionary`), hash sets (`HashSet`), tuples, and nullable values (`Nullable`). Mark the containing class `partial` and the source generator adds the save code. This works with MonoBehaviour, ScriptableObject, and `[Serializable]` classes, without changing the base class. You can also derive from `KSerializedMonoBehaviour` or `KSerializedScriptableObject`. The field keeps its type; the data is saved as JSON alongside Unity's own serialization.
- To add attributes in code, derive from `AttributeProcessor<T>`. `ProcessChildMemberAttributes` receives the parent `Type`.
- Use `KGUI.BeginBox` and `EndBox` to draw an IMGUI box from an `[OnInspectorGUI]` method. Changing the color in a list element's IMGUI callback will not change its UI Toolkit fields. For row colors, use `[ListDrawerSettings(ElementColor = "...")]`.

### Prefab references and lists

To override an individual reference in a prefab variant, use a field that Unity serializes directly, such as `[SerializeField] GameObject target;`. BoiledInspector does not automatically convert existing `[KSerializeField]` data to this format.

Unity applies list overrides by position, even if each row has an ID. If you override the reference in the second row of a variant and then swap the first two rows in the base prefab, the override can end up on a row with a different ID. After inserting, deleting, or reordering rows, reopen the variant and the scene and check each row’s ID and reference.

In Unity 6000.3.11f1 and 6000.3.28f1, we also saw references disappear from a list marked `[HideInInspector]` when we applied overrides for the entire component.

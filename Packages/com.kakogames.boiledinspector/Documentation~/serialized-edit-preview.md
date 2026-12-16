# Preview bulk edits before applying them

[日本語](serialized-edit-preview.ja.md)

When a custom editor tool changes several prices or references, show the old and new values first and wait for the user to review them. `BoiledInspector.Editor.SerializedEditPreview` keeps a snapshot of the reviewed values and does not write if the target or guarded values have changed.

## Usage

Pass the same `SerializedObject` to `TryCreate` and `TryApply`. For each `Change`, supply its property path, the old value your calculation used, and the new value. For example, use `shop.Array.data[0].price` for the first row's `price` field.

```csharp
using BoiledInspector.Editor;
using UnityEditor;

SerializedEditPreview preview;

void ReviewPrice(SerializedObject catalog, int oldPrice, int newPrice)
{
    preview?.Dispose();
    SerializedEditPreview.TryCreate(catalog, new[]
    {
        new SerializedEditPreview.Change("shop.Array.data[0].price", oldPrice, newPrice)
    }, out preview);
}

bool ApplyReviewedPrices(SerializedObject catalog)
{
    var accepted = preview?.TryApply(catalog, "Change shop prices") == true;
    preview?.Dispose();
    preview = null;
    return accepted;
}
```

If a preview was created, display `PropertyPath`, `Before`, and `After` from `Changes`.

`TryCreate` does not write to the original object or register an Undo step. It does not create a preview for an empty list, a list with no value changes, duplicate or missing paths, or expected values that do not match. Dispose of the preview when you replace it or close the window.

`TryApply` checks and stages all edits on a separate stream. It calls Unity's `ApplyModifiedProperties` once, and only if all edits can be written. One Undo step restores them. A preview cannot be reused after a successful apply. If the call returns `false`, build a new preview from the current values. Pending edits on the caller's stream are neither applied nor discarded.

## Scope

- Each preview targets one `ScriptableObject`. In Edit Mode, it can change `int` fields and `ScriptableObject` reference fields that Unity serializes normally. Use `Change.ForFloat(path, oldValue, newValue)` to change a finite `float`. The API does not support `double` or edits that only change the sign of zero. It cannot change the structure of a list or array. Multi-selection, values reached through `[SerializeReference]` or `[KSerializeField]`, and scene objects are out of scope.
- The entire top-level field that contains each edit is compared. For `shop.Array.data[0].price`, the guard covers `shop`. Swapping two rows with the same price is still rejected if their IDs or other values differ. Use `additionalGuards` to include other top-level fields on the same object that your calculation used.
- Immediately before applying, the caller must recheck rules that depend on other data, such as a room's shape in another asset or whether an item is valid. The API does not evaluate visibility or editing restrictions defined by Inspector attributes. Unity's normal serialization callbacks still run when applying edits.

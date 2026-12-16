# 適用前に一括変更を確認する

[English](serialized-edit-preview.md)

エディターの独自ツールで価格や参照先をまとめて変更するときは、変更前後の値を先に表示し、利用者が確認してから書き込めます。`BoiledInspector.Editor.SerializedEditPreview` は確認時点の値を保存し、適用時に対象や値が変わっていれば書き込みません。

## Usage

同じ `SerializedObject` を `TryCreate` と `TryApply` に渡します。各 `Change` にプロパティパス、計算に使った変更前の値、変更後の値を指定します。たとえばリストの先頭にある `price` なら、パスは `shop.Array.data[0].price` です。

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

プレビューを作れたら、`Changes` の `PropertyPath`、`Before`、`After` を表示します。

`TryCreate` は元のオブジェクトに書き込まず、Undo も記録しません。空の変更、すべて同じ値の変更、重複するパス、存在しないパス、指定した変更前の値が一致しない場合は、プレビューを作りません。作り直すときや画面を閉じるときは、使わなくなったプレビューを `Dispose` します。

`TryApply` は別のストリームで全件を検証し、すべて書き込める場合にだけ Unity の `ApplyModifiedProperties` を1回呼びます。変更は1回の Undo で戻せます。適用に成功したプレビューは再利用できません。`false` が返ったら現在の値からプレビューを作り直します。呼び出し元のストリームに未確定の編集があれば、それを確定したり破棄したりしません。

## Scope

- 対象は1個の `ScriptableObject` です。編集モードで、Unity が通常どおりシリアライズする `int` と `ScriptableObject` 型の参照欄を変更できます。有限の `float` を変更するときは、`Change.ForFloat(path, oldValue, newValue)` を使います。`double` は対象外です。`+0f` と `-0f` の間で符号だけを変える変更は受け付けません。リストや配列の構造は変更しません。複数選択、`[SerializeReference]` や `[KSerializeField]` を経由する値、シーンのオブジェクトは対象外です。
- 対象の欄を含む最上位フィールド全体を比較します。`shop.Array.data[0].price` なら `shop` が対象で、同じ価格の行を入れ替えた場合も、IDなどの値が異なれば変更を適用しません。計算に使った同じオブジェクトの最上位フィールドを `additionalGuards` で加えられます。
- 別アセットにある部屋の形や商品の有効性など、対象外のデータに依存する条件は、呼び出し元が適用直前に確かめます。APIはインスペクターの属性による表示条件や編集制限を評価しません。Unity が適用時に呼ぶ通常のシリアライズ処理は変えません。

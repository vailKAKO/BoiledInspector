[English](migrating.md)

# BoiledInspector に移行する

BoiledInspector は Unity 6 向けの無料のインスペクター拡張です。MIT ライセンスで、表示条件、ボタン、グループ、表、検索付きのドロップダウンを属性で指定できます。

Odinからの移行に対応しています。

## まず1つのコンポーネントで試す

1. 移行前のコードとデータをバックアップし、プロジェクトのコピーに BoiledInspector を[導入](https://github.com/vailKAKO/BoiledInspector/blob/main/README.ja.md#installation)してください。
2. 試すスクリプトで移行元の `using` を `using BoiledInspector;` に置き換えます。使っている属性と引数は[属性一覧](attributes.ja.md)で確認できます。
3. Unity で対象のコンポーネントを開き、条件を変えて項目の表示と編集を確かめます。ボタンや候補の選択も試し、意図した値が入り、必要な操作を Undo で戻せるかを確認してください。

下の表は BoiledInspector で確認した例です。同じ属性名でも、引数や動作が異なる場合があります。

| 属性 | BoiledInspector で確認した動作 |
| --- | --- |
| `ShowIf` / `HideIf` | 条件に応じて表示を切り替えます。アニメーションの指定は受け付けますが、表示はすぐに切り替わります。同じ項目に両方を付けると、どちらも表示を許す場合だけ表示されます。 |
| `Button` | ボタンを押すとメソッドを呼びます。戻り値の表示は `DrawResult = false` でオフにできます。`DirtyOnClick = false` は自動の Undo 登録と変更済みのマークを省きます。 |
| `ValueDropdown` | Unity がシリアライズするリストや配列では、行の候補選択と追加ボタンの候補選択を別々に設定できます。確定時に1回だけ反映する `OnlyChangeValueOnConfirm` と、ポップアップの最小サイズの指定に対応します。`CopyValues` と `DoubleClickToConfirm` は未対応です。 |
| `RequiredIn` / `DisallowModificationsIn` | 指定した種類のプレハブで値の未設定を検出し、対象の欄の編集を制限できます。既存のオーバーライドは診断に表示されますが、値はそのまま残ります。 |

## 表示条件と編集条件の書き方

移行元と同じ名前の `ShowIf` と `EnableIf` を使えます。新しく書くなら、いつ表示するかを `VisibleWhen`、いつ編集できるかを `EditableWhen` で指定できます。次の2つの欄はどちらも `advanced` がオンのときに表示され、`locked` がオフのときに編集できます。

```csharp
[ShowIf(nameof(advanced)), EnableIf(nameof(locked), optionalValue: false)]
public float speed;

[VisibleWhen(nameof(advanced)), EditableWhen(nameof(locked), false)]
public float acceleration;
```

`[ShowIf(nameof(ready), false)]` の `false` はアニメーションの指定です。この欄は `ready` が `true` のときに表示されます。`false` と比較するなら `[ShowIf(nameof(ready), optionalValue: false)]` と書きます。`HideIf` も同じ引数の取り方です。

旧版の BoiledInspector で第2引数の `bool` を比較値として使っていた場合は、再コンパイルする前に `optionalValue:` を付けてください。第2引数に型を付けず `default` と書くとアニメーションの指定になります。`null` と比較するなら `optionalValue: null` と書きます。列挙値は第2引数で比較します。`[HideIf(nameof(mode), Mode.Auto, false)]` のように第3引数でアニメーションを指定することもできます。

`VisibleWhen` と `EditableWhen` では、第2引数は常に比較する値です。`[VisibleWhen(nameof(ready), false)]` は `ready` が `false` のときに表示します。`expectedValue: false` と書いても同じです。

どちらの書き方でも `@` で始まる式を使えます。複数の属性があれば、表示と編集はそれぞれ対応する条件をすべて満たす必要があります。これらの条件で `ReadOnly` は解除できません。

## 保存データと独自の描画

移行元のシリアライザーで保存したデータは自動変換されません。元のデータを残して、移行先で値を保存し直せるかを確かめてください。

既存のプレハブに保存された `[KSerializeField]` のデータは新しい形式に自動変換されません。旧形式を使う Prefab Variant の移行はサポートしていません。旧形式の値を継承するプレハブを試す場合は、プロジェクトをバックアップしてからコピーで作業してください。`[ExperimentalPrefabSerialization]` は新しい保存形式を試すための属性です。この属性を付けても既存データは変換されません。本番データには使わないでください。

新規のプレハブでも `[KSerializeField]` の既定は旧形式です。0.1 系では本番用のプレハブや Prefab Variant で継承する値に `[KSerializeField]` を使わず、Unity 標準のシリアライズを使ってください。

- `Dictionary`、`HashSet`、タプル、`Nullable` は `[KSerializeField]` で保存できます。フィールドを持つクラスに `partial` を付けるとソースジェネレーターが保存処理を追加します。MonoBehaviour、ScriptableObject、`[Serializable]` のクラスで使え、既存の基底クラスを変える必要はありません。`KSerializedMonoBehaviour` または `KSerializedScriptableObject` を継承する方法もあります。フィールドの型は変わらず、データは Unity のシリアライズとは別に JSON で保存されます。
- 属性を追加する処理は `AttributeProcessor<T>` を継承して書きます。`ProcessChildMemberAttributes` は親の `Type` を受け取ります。
- `[OnInspectorGUI]` のメソッドで IMGUI の枠を描くときは `KGUI.BeginBox` / `EndBox` を使います。リストの要素の IMGUI コールバックで色を変えても UI Toolkit の入力欄には反映されません。行の色には `[ListDrawerSettings(ElementColor = "...")]` を使います。

### プレハブの参照とリスト

プレハブバリアントで参照先を個別に変える場合は、`[SerializeField] GameObject target;` のように Unity が直接保存するフィールドを使ってください。`[KSerializeField]` で保存した既存のデータはこの形式に自動変換されません。

リストの各行に ID を付けても、Unity は行の位置に基づいてオーバーライドを適用します。バリアントで2行目の参照先を変えたあと、元のプレハブで1行目と2行目を入れ替えると、別の ID の行にその変更が反映されることがあります。行の追加・削除・並べ替えのあとはバリアントとシーンを開き直し、各行の ID と参照先を確認してください。

Unity 6000.3.11f1 と 6000.3.28f1 では、コンポーネント全体に Apply を実行すると `[HideInInspector]` で隠したリストの参照が消えるケースも確認しました。

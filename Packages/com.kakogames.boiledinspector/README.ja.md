# BoiledInspector

[![ライセンス：MIT](Documentation~/images/license-mit.svg)](LICENSE.md)

[English](README.md)

BoiledInspector は Unity 向けの無料のインスペクター拡張です。MIT ライセンスで利用できます。

フィールドやメソッドに属性を付けると、カスタムエディタを書かずに表示条件、ボタン、グループ、表、検索付きのドロップダウンを指定できます。描画には UI Toolkit を使っています。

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

![Unity のインスペクターに表示した Enemy。右の例では Ranged にチェックを入れたため、Range が表示されています。](Documentation~/images/enemy-inspector.png)

<a id="特徴"></a>

## Why

- UI Toolkit が画面の構造を保持するため、IMGUI で描く場合に比べて再描画の負荷を抑えられます。最初に画面に収まる範囲を作り、閉じた項目の中身は開くまで作りません。数値や文字の欄と表のセルは簡易表示にし、ポインターやキーボードのフォーカスが移ると入力欄に切り替えます。[速度の測定結果](#performance)も参照してください。
- 既定では BoiledInspector の属性を使った型だけが対象です。それ以外は Unity 標準のインスペクターで表示します。
- カスタムエディタがあればそちらを優先します。PropertyDrawer、`[Range]`、`[Header]`、`[Tooltip]`、プレハブのオーバーライド表示、複数選択時の編集には Unity の `PropertyField` を使います。
- インスペクター表示用の属性は `[Conditional("UNITY_EDITOR")]` によりプレイヤービルドから除外されます。保存した値を読み込むときにも必要な `[KSerializeField]` は残ります。
- BoiledInspector は独自に実装し、MIT ライセンスで提供しています。

<a id="速度"></a>

## Performance

インスペクターを開くと、まず画面に収まる項目を表示します。画面外の項目は操作がないときやスクロールで近づいたときに表示し、閉じた折りたたみの中身は開いたときに表示します。

[100 回の計測結果と計測方法](https://github.com/vailKAKO/BoiledInspector/blob/main/docs/benchmark.ja.md)は GitHub に掲載しています。

<a id="表示の例"></a>

## What it looks like

Showcase サンプルでは表示条件で切り替わる欄、検索できる表、引数付きのボタンなどを試せます。

<a id="動作環境"></a>

## Requirements

BoiledInspector の最低要件は Unity 2022.3.62f1 です。macOS では Unity 2022.3 から Unity 6.7 まで、各系列の正式版を選んで動作を確認しました。すべてのパッチ版や、macOS 以外での動作を確認したわけではありません。

確認に使ったバージョン：`2022.3.62f1`、`2022.3.62f3`、`2023.1.22f1`、`2023.2.22f1`、`6000.0.85f2`、`6000.1.17f1`、`6000.2.15f1`、`6000.3.30f1`、`6000.4.12f1`、`6000.5.11f1`、`6000.6.12f1`、`6000.7.0f1`。

<a id="導入"></a>
<a id="install"></a>

## Installation

Package Manager の「Add package from git URL」に次の URL を入力してください。

```
https://github.com/vailKAKO/BoiledInspector.git?path=/Packages/com.kakogames.boiledinspector
```

<a id="実物を見る"></a>

## See it

1. BoiledInspector を導入したプロジェクトで Package Manager を開き、BoiledInspector の `Samples` から `Showcase` を取り込んでください。
2. `Tools > BoiledInspector > Samples > Showcase Window` を開きます。属性の例が 12 ページに分かれていて、各ページのソースで書き方を確認できます。

プレハブの種類に応じた表示や編集の切り替えは、取り込んだサンプルの `Data/Showcase Behaviour.prefab` で試せます。

<a id="属性"></a>

## Attributes

[属性一覧](https://github.com/vailKAKO/BoiledInspector/blob/main/docs/attributes.ja.md)では、各属性の用途や使い方を確認できます。主な属性は次のとおりです。

| 分類 | 属性 |
| --- | --- |
| ラベル | `LabelText` `LabelWidth` `HideLabel` `SuffixLabel` `PropertyTooltip` |
| 飾り | `Title` `HorizontalLine` `Blockquote` `InfoBox` `DetailedInfoBox` `TypeInfoBox` `GUIColor` `PropertySpace` `Indent` `PropertyOrder` `HideMonoScript` `ShowDrawerChain` |
| 条件 | `VisibleWhen` `EditableWhen` `ShowIf` `HideIf` `EnableIf` `DisableIf` `ReadOnly` `EnableGUI` `DisableContextMenu`。再生中かどうか（`HideInPlayMode` など）、インラインエディタ内かどうか（`HideInInlineEditors` `ShowInInlineEditors` `DisableInInlineEditors`）、プレハブのどれを見ているか（`HideInPrefabAssets` `DisableInPrefabInstances` など）での条件もあります |
| 値 | `MinValue` `MaxValue` `Wrap` `Required` `RequiredListLength` `ValidateInput` `OnValueChanged` `DelayedProperty` `ShowInInspector` `InlineProperty` `DisplayAsString` |
| 描き方 | `PropertyRange` `MinMaxSlider` `ProgressBar` `Unit` `Tag` `Layer` `Scene` `EnumToggleButtons` `EnumPaging` `ToggleLeft` `MultiLineProperty` `ColorPalette` `FilePath` `FolderPath` `InlineButton` `CustomValueDrawer` |
| オブジェクト | `PreviewField` `InlineEditor` `AssetsOnly` `SceneObjectsOnly` `ChildGameObjectsOnly` `AssetList` `AssetSelector`。`[SerializeReference]` のフィールドには型を選ぶ欄が付き、`TypeFilter` や `HideReferenceObjectPicker` で制御できます |
| メソッド | `Button`（引数つきも可） `OnInspectorGUI` `OnInspectorInit` `OnInspectorDispose` `OnStateUpdate` `CustomContextMenu` |
| リスト | `ListDrawerSettings` `TableList`（列幅ドラッグ調整つき） `TableColumnWidth` `HideInTables` `TableMatrix` `Searchable`（クラス・リスト・表） `OnCollectionChanged` `DictionaryDrawerSettings` |
| 選択肢 | `ValueDropdown`（`ValueDropdownItem<T>`、`ValueDropdownList<T>`） |
| グループ | `HorizontalGroup` `VerticalGroup` `BoxGroup` `FoldoutGroup` `TitleGroup` `TabGroup` `ToggleGroup` `ButtonGroup` `ResponsiveButtonGroup` `ShowIfGroup` `HideIfGroup` |

<a id="評価される文字列"></a>

### Strings that are evaluated

条件、選択肢の取得元、コールバックを受け取る属性には次のいずれかを文字列で指定します。

- メンバーの名前: その属性を付けたメンバーと同じクラスのフィールド、プロパティ、メソッド（`"isBoss"`、`nameof(GetKeys)`）
- `@` で始まる式（C# の書き方）: `"@kind == Kind.Boss || hp > 100"`、`"@MyData.GetAllKeys()"`、`"@Settings.instance.showAdvanced"`

式の中の `$value` はメンバーの値、`$index` はそのメンバーを含むリスト要素のインデックス、`$root` はインスペクターで表示しているオブジェクトです。式は型ごとに 1 度だけ解析してデリゲートにコンパイルします。式に誤りがあると、その項目にエラーが表示されます。

<a id="グループ"></a>

### Groups

グループはパスで指定します。たとえば `"A/B"` は `A` の中にある `B` を指します。

```csharp
[HorizontalGroup("Split", Width = 0.5f)] [BoxGroup("Split/Left")]  public int a;
[HorizontalGroup("Split", Width = 0.5f)] [BoxGroup("Split/Right")] public int b;
```

<a id="unity-がシリアライズしない値"></a>

### Values Unity does not serialize

再生中の状態を確認するには、プロパティやシリアライズされないフィールドに `[ShowInInspector]` を付けます。インスペクターにはオブジェクトから読み取った現在の値が表示されます。単独の値には入力欄が付き、オブジェクト、リスト、集合、辞書を開くとメンバーや要素が並びます。2 次元配列やジャグ配列は `[TableMatrix]` で表として編集できます。

<a id="unity-がシリアライズしない値を保存する"></a>

### Saving what Unity does not serialize

> 0.1 系では、本番用のプレハブや Prefab Variant で継承する値には Unity 標準のシリアライズを使ってください。実験機能の `[ExperimentalPrefabSerialization]` は本番データには使わないでください。既存の `[KSerializeField]` データは自動変換されず、旧形式の Prefab Variant の移行には対応していません。旧形式の値を継承するプレハブを試す場合は、バックアップを取ってコピーで作業してください。

`[KSerializeField]` を付けると、Unity がシリアライズしないフィールド（`Dictionary`、`HashSet`、タプル、null 許容型）を型を変えずに保存できます。クラスに `partial` を付けると、ソースジェネレーターが保存処理を追加します。基底クラスはそのままで構いません。

```csharp
public partial class Enemy : SomeOtherBase
{
    [KSerializeField, NonSerialized] Dictionary<string, int> loot = new();
}
```

`MonoBehaviour` や `ScriptableObject` に保存処理を追加できない場合はコンパイルエラーになり、`partial` を付ける場所が示されます。`[Serializable]` のクラスでフィールドが保存されない場合はインスペクターにエラーが表示されます。

*Project Settings > BoiledInspector > Compile-Time Checks* をオンにすると、後者もコンパイルエラー（KI0005）として検出できます。Roslyn のアナライザーを使うとコンパイル時間が延びるため、既定ではオフです。asmdef を使う場合は references に `BoiledInspector.CompileChecks` を追加してください。

<a id="シリアライズできるコレクションと省略可能な値"></a>

### Serializable collections and optional values

次の型は Unity が保存します。

- `SerializableDictionary<TKey, TValue>` は 2 列の表で編集します。キーが重複すると警告が出ます。
- `SerializableHashSet<T>` はリストで編集します。値が重複すると警告が出ます。
- `SerializableNullable<T>` はチェックボックスと値を 1 行に並べて編集します。

```csharp
public SerializableDictionary<string, int> prices = new();
public SerializableHashSet<string> traits = new();
public SerializableNullable<float> overrideGravity = new(9.81f);
```

<a id="独自の属性"></a>

### Your own attributes

`AttributeDrawer<TAttribute>` を継承すると、属性を付けたメンバーの値の描画方法を変更できます。`AttributeDecorator<TAttribute>` なら、入力欄を置き換えずに要素や規則を追加できます。BoiledInspector がこれらのクラスを自動で検出します。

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

<a id="エディタウィンドウ"></a>

[適用前に一括変更を確認する](Documentation~/serialized-edit-preview.ja.md)

### Editor windows

- `EditorWindow` の代わりに `KEditorWindow` を継承すると、ウィンドウ自身のフィールドと `[Button]` のメソッドから画面が組まれます。
- `KMenuEditorWindow` を継承すると、左側に検索できるツリーメニュー、右側に選択したアセットや通常の C# オブジェクトのインスペクターを並べるツールウィンドウを作れます。

<a id="コードから属性を変更する"></a>

### Changing attributes from code

複数のフィールドに同じ規則を適用するには、エディタ用のアセンブリで `AttributeProcessor<T>` を継承します。型のメンバーに属性を追加したり、既存の属性を置き換えたりできます。

<a id="インスペクターで-imgui-を使う"></a>

### IMGUI inside the inspector

`[OnInspectorGUI]` のメソッドとリストのコールバック（`OnTitleBarGUI`、`OnBeginListElementGUI`、`OnEndListElementGUI`）は IMGUI で動作します。ほかの項目と見た目を合わせるには `KGUI.BeginBox("Title")` / `KGUI.EndBox()` や `KGUI.Title(...)` を使います。

<a id="設定"></a>

## Settings

設定は *Project Settings > BoiledInspector* またはコードの `BoiledInspectorSettings.instance` から変更できます。保存先は `ProjectSettings/BoiledInspectorSettings.asset` です。

- `DrawMode`: 既定では属性を使った型だけが対象です。カスタムエディタのない MonoBehaviour と ScriptableObject をすべて対象にすることもできます。
- `ListItemsPerPage`: リストと表で 1 ページに表示する件数です。既定は 15 件です。
- `UseLightFields`: 既定ではオンです。数値、文字、列挙型、チェックボックスは簡易表示にし、ポインターやキーボードのフォーカスが移ると Unity の入力欄に切り替えます。オフにすると最初からすべての入力欄を作ります。
- `UseStandardTextGenerator`: 既定ではオンです。Unity 6.3 のエディタは約 100 種類の字形でフォントアトラスがいっぱいになり、それ以降の文字を描けない場合があります。特に日本語などで起きやすいため、BoiledInspector の要素には標準のテキストジェネレーターを使います。複雑な文字の組版が必要な場合はオフにしてください。

<a id="ほかの属性ベースのインスペクターから移るとき"></a>

## Migrating from another attribute-driven inspector

属性名が同じでも引数や保存形式が異なる場合があります。まず 1 つのコンポーネントで試してください。[移行ガイド](https://github.com/vailKAKO/BoiledInspector/blob/main/docs/migrating.ja.md)に手順とコード例があります。

<a id="ライセンス"></a>

## License

MIT。[日本語の参考訳](LICENSE.ja.md)と[原文](LICENSE.md)を参照してください。

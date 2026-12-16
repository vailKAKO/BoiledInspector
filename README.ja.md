# BoiledInspector

<!-- brand-header -->
<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/branding/readme-header-dark.svg">
  <img src="docs/assets/branding/readme-header-light.svg" alt="" width="800" height="240">
</picture>
<!-- /brand-header -->

[![ライセンス：MIT](Packages/com.kakogames.boiledinspector/Documentation~/images/license-mit.svg)](LICENSE)

[English](README.md)

[ドキュメント](https://vailkako.github.io/BoiledInspector/index.ja.html)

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

![Unity のインスペクターに表示した Enemy。右の例では Ranged にチェックを入れたため、Range が表示されています。](Packages/com.kakogames.boiledinspector/Documentation~/images/enemy-inspector.png)

<a id="特徴"></a>

## Why

- UI Toolkit が画面の構造を保持するため、IMGUI で描く場合に比べて再描画の負荷を抑えられます。最初に画面に収まる範囲を作り、閉じた項目の中身は開くまで作りません。数値や文字の欄と表のセルは簡易表示にし、ポインターやキーボードのフォーカスが移ると入力欄に切り替えます。[速度の測定結果](#performance)も参照してください。
- 既定では BoiledInspector の属性を使った型だけが対象です。それ以外は Unity 標準のインスペクターで表示します。
- カスタムエディタがあればそちらを優先します。PropertyDrawer、`[Range]`、`[Header]`、`[Tooltip]`、プレハブのオーバーライド表示、複数選択時の編集には Unity の `PropertyField` を使います。
- インスペクター表示用の属性は `[Conditional("UNITY_EDITOR")]` によりプレイヤービルドから除外されます。保存した値を読み込むときにも必要な `[KSerializeField]` は残ります。
- BoiledInspector は独自に実装し、MIT ライセンスで提供しています。

<a id="速度"></a>

## Performance

同じ設定画面で 240 項目すべてを表示し、3 種類のインスペクターの処理時間を比べました。Unity を 100 回独立に起動しました。単位はミリ秒で、短いほど高速です。

Unity 6000.3.11f1、Apple M2 Max、BoiledInspector 0.1 の開発版。

<!-- charts -->
棒は中央値、横線は測定値の第 10〜第 90 パーセンタイル（P10〜P90）です。

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/benchmark-first-show-ja-dark.svg">
  <img src="docs/images/benchmark-first-show-ja-light.svg" alt="ウォームアップ後に開く（ms）。各方式の中央値は表に記載。" width="560">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/images/benchmark-repaint-ja-dark.svg">
  <img src="docs/images/benchmark-repaint-ja-light.svg" alt="再描画 1 回（ms）。各方式の中央値は表に記載。" width="560">
</picture>
<!-- /charts -->

<!-- timings -->
| 対象 | 描画方法 | ウォームアップ後に開く (ms) | 再描画 1 回 (ms) | 先に測った組の最初の描画 (ms) | 後に測った組の最初の描画 (ms) |
| --- | --- | ---: | ---: | ---: | ---: |
| 240 項目すべてを表示 | BoiledInspector | 20.28 | 0.39 | 105.34 | 21.79 |
| 240 項目すべてを表示 | 有料アセット | 42.90 | 7.70 | 242.02 | 44.77 |
| 240 項目すべてを表示 | OSS | 139.02 | 1.28 | 230.41 | 148.53 |
<!-- /timings -->

BoiledInspector が画面外の項目を作る時間と、表示条件を定期的に確かめる時間は別に測りました。表示時間はバッチモードの Unity でインスペクターを作り始めてから、計測用ウィンドウの同期描画が終わるまでです。ディスプレイに映るまでの時間や入力の遅延、FPS は測っていません。[測定条件と結果の範囲](docs/benchmark.ja.md)

<a id="表示の例"></a>

## What it looks like

<!-- gallery -->
Unity エディタのダークテーマで撮影しました。画像を選ぶと各ページの全体を確認できます。

<a href="docs/showcase.ja.md"><img src="docs/images/showcase/showcase-window.png" alt="ショーケースのウィンドウ。左にページの一覧、右に表のページ"></a>

<table>
<tr>
<td valign="top"><a href="docs/showcase.ja.md#07-tables"><img src="docs/images/showcase/07-tables-crop.png" width="380" alt="敵の表とページ送りのある商品表"></a><br>表: スライダーを入れた列、ページ送りと検索欄のある <code>TableList</code>、<code>TableMatrix</code>。</td>
<td valign="top"><a href="docs/showcase.ja.md#05-groups"><img src="docs/images/showcase/05-groups-crop.png" width="380" alt="ボックス、折りたたみ、タイトル、横並び、タブ、トグルのグループ"></a><br>グループ: <code>BoxGroup</code>、<code>FoldoutGroup</code>、<code>TitleGroup</code>、<code>HorizontalGroup</code>、<code>TabGroup</code>、<code>ToggleGroup</code>。パスで入れ子にできます。</td>
</tr>
<tr>
<td valign="top"><a href="docs/showcase.ja.md#02-conditions"><img src="docs/images/showcase/02-conditions-crop.png" width="380" alt="条件で表示・非表示・無効になる欄"></a><br>条件: <code>ShowIf</code>、<code>HideIf</code>、<code>EnableIf</code>、<code>DisableIf</code>、<code>ReadOnly</code> と、プレイ中・編集中だけ効く版。</td>
<td valign="top"><a href="docs/showcase.ja.md#03-values"><img src="docs/images/showcase/03-validation-crop.png" width="380" alt="欄の上に出るエラーと警告のメッセージ"></a><br>検証: <code>Required</code> と <code>ValidateInput</code> が、欄の上にメッセージを出します。</td>
</tr>
<tr>
<td valign="top"><a href="docs/showcase.ja.md#04-drawers"><img src="docs/images/showcase/04-drawers-crop.png" width="380" alt="スライダー、進捗バー、列挙のボタン"></a><br>描き方: <code>PropertyRange</code>、<code>MinMaxSlider</code>、<code>ProgressBar</code>、<code>EnumToggleButtons</code>、<code>EnumPaging</code>。</td>
<td valign="top"><a href="docs/showcase.ja.md#06-lists"><img src="docs/images/showcase/06-nested-list-crop.png" width="380" alt="要素の中にリストがある波のリスト"></a><br>リスト: <code>ListDrawerSettings</code> で、行の色、独自の追加ボタン、要素の中のリストを指定できます。</td>
</tr>
<tr>
<td valign="top"><a href="docs/showcase.ja.md#08-buttons-and-callbacks"><img src="docs/images/showcase/08-buttons-crop.png" width="380" alt="大きさや引数の違うボタン"></a><br>ボタン: <code>Button</code>。大きさ、色、引数、クラスの引数を指定できます。</td>
<td valign="top"><a href="docs/showcase.ja.md#12-serialization"><img src="docs/images/showcase/12-serialization-crop.png" width="380" alt="KSerializeField で保存した辞書、集合、入れ子のコレクション"></a><br>保存: <code>KSerializeField</code> で、辞書・集合・入れ子のコレクションを型を変えずに保存します。基底クラスはそのままで、クラスに <code>partial</code> を付けるだけです。</td>
</tr>
<tr>
<td valign="top"><a href="docs/showcase.ja.md#the-hierarchy"><img src="docs/images/showcase/hierarchy.png" width="226" alt="色付きの見出しと区切り、コンポーネントのアイコン、木の線のある Hierarchy"></a></td>
<td valign="top">Hierarchy: 色付きの見出しと区切り、コンポーネントのアイコン、ツリーの接続線、行の区切り、1 行おきの背景色を <i>Project Settings &gt; BoiledInspector</i> で個別に設定できます。見出しと区切りのオブジェクトは設定に応じてビルドから除外できます。</td>
</tr>
</table>
<!-- /gallery -->

[ショーケースの画像一覧](docs/showcase.ja.md)では各ページの全体、Showcase Window、Hierarchy の表示例を確認できます。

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

[5 本のミニゲームで使った編集画面](docs/minigame-use-cases.ja.md)もあります。

Package Manager から BoiledInspector の「Showcase」サンプルを取り込み、**Tools > BoiledInspector > Samples > Showcase Window** を開いてください。属性の例を 12 ページに分けて紹介しています。各ページのソースコードで書き方を確認できます。プレハブの種類による違いは、サンプルの `Data/Showcase Behaviour.prefab` で試せます。

<a id="属性"></a>

## Attributes

[属性一覧](docs/attributes.ja.md)では、各属性の用途や使い方を確認できます。主な属性は次のとおりです。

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

[適用前に一括変更を確認する](Packages/com.kakogames.boiledinspector/Documentation~/serialized-edit-preview.ja.md)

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

属性名が同じでも引数や保存形式が異なる場合があります。まず 1 つのコンポーネントで試してください。[移行ガイド](docs/migrating.ja.md)に手順とコード例があります。

<a id="ライセンス"></a>

## License

MIT。[日本語の参考訳](LICENSE.ja.md)と[原文](LICENSE)を参照してください。

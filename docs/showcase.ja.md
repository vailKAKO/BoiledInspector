# ショーケース

[English](showcase.md)

macOS の Unity 6000.3 で、Showcase サンプルをダークテーマで表示した画面です。サンプルの `Data` フォルダに各ページのアセットがあります。具体的な書き方は各ページのソースコードで確認できます。

## ショーケースのウィンドウ

`Tools > BoiledInspector > Samples > Showcase Window` で `KMenuEditorWindow` を開きます。左側の検索可能なツリーでページを選ぶと、右側に内容が表示されます。

![ショーケースで「07 Tables」を選択した画面](images/showcase/showcase-window.png)

## 各ページの全体

ページ内の見出しはその下の項目に使っている属性の名前です。各画像はページの先頭から末尾までを収めています。

<a id="01-labels-and-decoration"></a>

### 01 Labels and decoration（ラベルと装飾）

`LabelText` `LabelWidth` `HideLabel` `SuffixLabel` `PropertyTooltip` `Title` `InfoBox` `DetailedInfoBox` `Blockquote` `HorizontalLine` `GUIColor` `PropertySpace` `Indent` `PropertyOrder` `ShowDrawerChain` `TypeInfoBox`

![01 Labels and decoration：ラベルと装飾](images/showcase/01-labels-and-decoration.png)

<a id="02-conditions"></a>

### 02 Conditions（表示と編集の条件）

`ShowIf` `HideIf` `EnableIf` `DisableIf` `ReadOnly` と再生中・編集中に使う属性、`ShowIfGroup` `HideIfGroup`。サンプルのコードでは `VisibleWhen` と `EditableWhen` も使っています。

![02 Conditions：表示と編集の条件](images/showcase/02-conditions.png)

<a id="03-values"></a>

### 03 Values（値の検証と表示）

`MinValue` `MaxValue` `Wrap` `Required` `ValidateInput` `OnValueChanged` `DelayedProperty` `ShowInInspector` `EnableGUI` `DisplayAsString` `InlineProperty`

![03 Values：値の検証と表示](images/showcase/03-values.png)

<a id="04-drawers"></a>

### 04 Drawers（入力欄の種類）

`PropertyRange` `MinMaxSlider` `ProgressBar` `EnumToggleButtons` `EnumPaging` `ToggleLeft` `MultiLineProperty` `FilePath` `FolderPath` `InlineButton` `Unit` `Tag` `Layer` `Scene` `ColorPalette` `ValueDropdown` `CustomValueDrawer` `DrawWithUnity`。ページ自体には `Searchable` と `HideMonoScript` を指定しています。

![04 Drawers：入力欄の種類](images/showcase/04-drawers.png)

<a id="05-groups"></a>

### 05 Groups（グループ）

`BoxGroup` `FoldoutGroup` `TitleGroup` `HorizontalGroup` `VerticalGroup` `TabGroup` `ToggleGroup` `ButtonGroup` `ResponsiveButtonGroup`。パスでグループを入れ子にする例と、クラスにグループを指定する例があります。サンプルのコードには `Toggle` の例もあります。

![05 Groups：グループ](images/showcase/05-groups.png)

<a id="06-lists"></a>

### 06 Lists（リスト）

`ListDrawerSettings` で要素数の入力欄、行の背景、枠線、行選択、並べ替えのアニメーションを設定できます。`RequiredListLength`、`Searchable`、`CollectionChangeInfo` を受け取る `OnCollectionChanged`、リストの入れ子も試せます。

![06 Lists：リスト](images/showcase/06-lists.png)

<a id="07-tables"></a>

### 07 Tables（表）

`TableList` `TableColumnWidth` `HideInTables` `TableMatrix` `DictionaryDrawerSettings` `SerializableDictionary` `SerializableHashSet` `SerializableNullable` `SerializableTuple`

![07 Tables：表](images/showcase/07-tables.png)

<a id="08-buttons-and-callbacks"></a>

### 08 Buttons and callbacks（ボタンとコールバック）

クラスを引数に取る例を含む `Button`、`OnInspectorGUI` `OnInspectorInit` `OnInspectorDispose` `OnInspectorDestroy` `OnStateUpdate` `CustomContextMenu` `DisableContextMenu` `KGUI`。サンプルのコードには `OnInspectorDisable` もあります。

![08 Buttons and callbacks：ボタンとコールバック](images/showcase/08-buttons-and-callbacks.png)

<a id="09-expressions"></a>

### 09 Expressions（式）

メッセージ、条件、上限と下限、色、検証、リストで `@` から始まる式を使います。`$value` と `$index` の使用例もあります。

![09 Expressions：式](images/showcase/09-expressions.png)

<a id="10-references"></a>

### 10 References（参照）

`[SerializeReference]` に `TypeFilter` と `HideReferenceObjectPicker` を組み合わせる例、欄の横や下に `PreviewField` を配置する例のほか、`AssetsOnly` `SceneObjectsOnly` `AssetSelector` `AssetList` `InlineEditor` `HideInInlineEditors` `ShowInInlineEditors` `DisableInInlineEditors` を確認できます。

![10 References：参照](images/showcase/10-references.png)

<a id="11-extending"></a>

### 11 Extending（独自の属性）

`AttributeDrawer<T>` と `AttributeDecorator<T>` で独自の属性を定義し、`Order` で順序を指定します。独自のグループには `AttributeGroupDrawer<T>` を使います。

![11 Extending：独自の属性](images/showcase/11-extending.png)

<a id="12-serialization"></a>

### 12 Serialization（シリアライズ）

`KSerializedScriptableObject` に `KSerializeField` と `ShowSerializedData` を指定し、辞書、集合、タプル、null 許容型とその入れ子を型を変えずに保存します。基底クラスを変えずに `partial` を使う例もあります。画像ではすべての項目を展開しています。

![12 Serialization：シリアライズ](images/showcase/12-serialization.png)

<a id="example---game-config"></a>

### Example - Game Config（ゲームの設定例）

ゲーム設定のアセットに、タブ、単位、進捗バー、列挙型のボタン、検索欄をまとめています。

![Example - Game Config：ゲームの設定例](images/showcase/example-game-config.png)

<a id="the-hierarchy"></a>

## Hierarchy の表示

見出しと区切り、ツリーの接続線、行の境界線や背景色、アクティブ状態の切り替え、コンポーネントのアイコンを表示できます。どれも既定ではオフです。`Project Settings > BoiledInspector` からオンにしてください。画像の見出しと区切りは `GameObject > BoiledInspector > Header` と `Separator` で作成しました。その下には通常の子オブジェクトが並んでいます。

![装飾を有効にした Hierarchy ウィンドウ](images/showcase/hierarchy.png)

## 拡大図

07：スライダーを含む表と、ページ送りや検索欄を備えた表。

![07：スライダーを含む表と、ページ送りや検索欄を備えた表。](images/showcase/07-tables-crop.png)

05：ボックス、折りたたみ、タイトル、横並び、タブ、トグル、入れ子のグループ。

![05：ボックス、折りたたみ、タイトル、横並び、タブ、トグル、入れ子のグループ。](images/showcase/05-groups-crop.png)

02：表示、非表示、無効、読み取り専用の入力欄。

![02：表示、非表示、無効、読み取り専用の入力欄。](images/showcase/02-conditions-crop.png)

03：`Required` と `ValidateInput` のメッセージ。

![03：`Required` と `ValidateInput` のメッセージ。](images/showcase/03-validation-crop.png)

04：スライダー、進捗バー、列挙型のボタンとページ送り。

![04：スライダー、進捗バー、列挙型のボタンとページ送り。](images/showcase/04-drawers-crop.png)

04：単位と、タグ、レイヤー、シーン、色の選択欄。

![04：単位と、タグ、レイヤー、シーン、色の選択欄。](images/showcase/04-pickers-crop.png)

06：行選択と、選択結果の表示。

![06：行選択と、選択結果の表示。](images/showcase/06-lists-crop.png)

06：行の色、独自の追加処理、各要素の中のリスト。

![06：行の色、独自の追加処理、各要素の中のリスト。](images/showcase/06-nested-list-crop.png)

08：大きさや色の違うボタンと、クラスなどを引数に取るボタン。

![08：大きさや色の違うボタンと、クラスなどを引数に取るボタン。](images/showcase/08-buttons-crop.png)

12：`KSerializeField` で保存した辞書、集合、入れ子のコレクション。

![12：`KSerializeField` で保存した辞書、集合、入れ子のコレクション。](images/showcase/12-serialization-crop.png)

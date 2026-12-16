<a id="boiledinspector-ショーケース"></a>

# BoiledInspector Showcase

[English](README.md)

サンプル全体で 115 種類の属性を確認できます。属性のページが 12 ページ、設定例が 2 つあり、プレハブも付属しています。

<a id="サンプルを開く"></a>

## Looking at it

- `Tools > BoiledInspector > Samples > Showcase Window` を選ぶと、すべてのページが 1 つのウィンドウにまとまります。左側のツリーでページを検索して選ぶと、右側に内容が表示されます。
- `Data/` には同じページがアセットとして入っています。Project ウィンドウで選ぶと、自分の型を使うときと同じようにインスペクターで確認できます。
- `Data/Showcase Behaviour.prefab` ではコンポーネントの置き場所による違いを試せます。プレハブを開いたときと、シーンにドラッグしたときのインスペクターを比べてください。

`Tools > BoiledInspector > Samples > Create Showcase Assets` を選ぶと、`Data/` にないアセットを作成します。ページを初期状態に戻すには、対応するアセットを削除してから実行してください。

<a id="各ページの内容"></a>

## The pages

| ページ | 確認できる項目 |
| --- | --- |
| 01 Labels and decoration | `LabelText` `LabelWidth` `HideLabel` `SuffixLabel` `PropertyTooltip` `Title` `InfoBox` `DetailedInfoBox` `Blockquote` `HorizontalLine` `GUIColor` `PropertySpace` `Indent` `PropertyOrder` `ShowDrawerChain` `TypeInfoBox` |
| 02 Conditions | `ShowIf` `HideIf` `EnableIf` `DisableIf` `ReadOnly` と再生中・編集中に使う属性、`ShowIfGroup` `HideIfGroup`。サンプルのコードでは `VisibleWhen` と `EditableWhen` も使っています。 |
| 03 Values | `MinValue` `MaxValue` `Wrap` `Required` `ValidateInput` `OnValueChanged` `DelayedProperty` `ShowInInspector` `EnableGUI` `DisplayAsString` `InlineProperty` |
| 04 Drawers | `PropertyRange` `MinMaxSlider` `ProgressBar` `EnumToggleButtons` `EnumPaging` `ToggleLeft` `MultiLineProperty` `FilePath` `FolderPath` `InlineButton` `Unit` `Tag` `Layer` `Scene` `ColorPalette` `ValueDropdown` `CustomValueDrawer` `DrawWithUnity`。ページ自体には `Searchable` と `HideMonoScript` を指定しています。 |
| 05 Groups | `BoxGroup` `FoldoutGroup` `TitleGroup` `HorizontalGroup` `VerticalGroup` `TabGroup` `ToggleGroup` `ButtonGroup` `ResponsiveButtonGroup`。パスでグループを入れ子にする例と、クラスにグループを指定する例があります。サンプルのコードには `Toggle` の例もあります。 |
| 06 Lists | `ListDrawerSettings` で要素数の入力欄、行の背景、枠線、行選択、並べ替えのアニメーションを設定できます。`RequiredListLength`、`Searchable`、`CollectionChangeInfo` を受け取る `OnCollectionChanged`、リストの入れ子も試せます。 |
| 07 Tables | `TableList` `TableColumnWidth` `HideInTables` `TableMatrix` `DictionaryDrawerSettings` `SerializableDictionary` `SerializableHashSet` `SerializableNullable` `SerializableTuple` |
| 08 Buttons and callbacks | クラスを引数に取る例を含む `Button`、`OnInspectorGUI` `OnInspectorInit` `OnInspectorDispose` `OnInspectorDestroy` `OnStateUpdate` `CustomContextMenu` `DisableContextMenu` `KGUI`。サンプルのコードには `OnInspectorDisable` もあります。 |
| 09 Expressions | メッセージ、条件、上限と下限、色、検証、リストで `@` から始まる式を使います。`$value` と `$index` の使用例もあります。 |
| 10 References | `[SerializeReference]` に `TypeFilter` と `HideReferenceObjectPicker` を組み合わせる例、欄の横や下に `PreviewField` を配置する例のほか、`AssetsOnly` `SceneObjectsOnly` `AssetSelector` `AssetList` `InlineEditor` `HideInInlineEditors` `ShowInInlineEditors` `DisableInInlineEditors` を確認できます。 |
| 11 Extending | `AttributeDrawer<T>` と `AttributeDecorator<T>` で独自の属性を定義し、`Order` で順序を指定します。独自のグループには `AttributeGroupDrawer<T>` を使います。 |
| 12 Serialization | `KSerializedScriptableObject` に `KSerializeField` と `ShowSerializedData` を指定し、辞書、集合、タプル、null 許容型とその入れ子を型を変えずに保存します。基底クラスを変えずに `partial` を使う例もあります。 |
| Showcase Behaviour (prefab) | `HideInPrefabAssets` などのプレハブ条件 8 種類と `ShowIn` `HideIn` `EnableIn` `DisableIn`、`RequiredIn`、`DisallowModificationsIn`、`ChildGameObjectsOnly` |

各ページのコードは `Pages/<name>.cs` にあります。

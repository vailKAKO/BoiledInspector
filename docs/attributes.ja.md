# 属性一覧

[English](attributes.md)

BoiledInspector の属性を用途別に掲載しています。

用途から探す：

- [ラベル](#labels)
- [装飾](#decoration)
- [表示と編集の条件](#conditions)
- [状況に応じた設定](#conditions-by-context)
- [値](#values)
- [描画](#drawing)
- [メソッド](#methods)
- [コレクション](#collections)
- [選択肢](#choices)
- [グループ](#groups)
- [シリアライズ](#serialization)
- [Unity標準の描画](#handing-back-to-unity)
- [インスペクターのライフサイクル](#inspector-lifetime)
- [その他](#more)
- [抽象基底クラス](#abstract-base-classes)

<a id="labels"></a>

## ラベル

### `LabelText`

ラベルの文言を変えます。

表示名を変えても、フィールド名や保存済みのデータは変わりません。

```csharp
[LabelText("Spawn rate")]
```

### `LabelWidth`

ラベルの幅をピクセル単位で固定します。

同じ行に並ぶ項目でラベルだけの幅をそろえたいときに使います。

```csharp
[LabelWidth(140)]
```

### `HideLabel`

ラベルを隠します。

名前を別の見出しで示している場合に使います。入力欄は残ります。

```csharp
[HideLabel]
```

### `SuffixLabel`

値の後ろに単位などの小さなラベルを付けます。

第2引数を true にすると入力欄に重ねます。数値を単位換算する機能ではありません。

```csharp
[SuffixLabel("px", true)]
```

### `PropertyTooltip`

シリアライズされるフィールド以外のメンバーにツールチップを付けます。フィールドには Unity の `[Tooltip]` を使います。

値の意味を短く補足できます。表示にはポインターをラベルに合わせます。

```csharp
[PropertyTooltip("Time between spawns")]
```

<a id="decoration"></a>

## 装飾

### `Title`

項目の上に見出しを表示します。

罫線なしの見出しだけを置けます。複数の欄をまとめるにはグループ属性を使います。

```csharp
[Title("Spawning", horizontalLine: false)]
```

### `InfoBox`

項目の上にメッセージボックスを表示します。

設定が足りないときだけ補足を出すなど、表示条件を指定できます。

```csharp
[InfoBox("Choose a spawn point.", nameof(NeedsSpawnPoint))]
```

### `GUIColor`

項目に色を付けます。

入力欄の色に使います。対象フィールドの値を別の色に変えるものではありません。

```csharp
[GUIColor(0.8f, 0.5f, 0.2f)]
```

### `PropertySpace`

項目の上下に余白を設けます。

前後の余白を別々に指定できます。見出しを加えずに区切りたいときに使います。

```csharp
[PropertySpace(8, 4)]
```

### `Indent`

指定した段数だけ項目を字下げします。

項目を見た目で一段下げたいときに使います。グループの階層は変わりません。

```csharp
[Indent(2)]
```

### `PropertyOrder`

表示順を指定します。小さい値が先で、指定のない項目は 0 として扱います。

宣言の順番を変えずに、特に目立たせたい欄を手前に出せます。

```csharp
[PropertyOrder(-10)]
```

### `HorizontalLine`

項目の上に横の区切り線を引きます。

隣り合う設定の間に区切りを入れるときに使います。高さは最低1です。

```csharp
[HorizontalLine(2)]
```

### `Blockquote`

項目の上に引用や注記を表示し、左端に色付きの縦線を引きます。

短い注記を欄の近くに置けます。条件を指定して必要なときだけ見せることもできます。

```csharp
[Blockquote("Applies to the next wave.")]
```

### `TypeInfoBox`

クラスや構造体に付けると、インスペクターの先頭にメッセージボックスを表示します。

オブジェクト全体の前提を、特定のフィールドではなく型の側で説明できます。

```csharp
[TypeInfoBox("Settings for enemy waves.")]
```

<a id="conditions"></a>

## 表示と編集の条件

### `VisibleWhen`

条件が真のときに項目を表示します。比較値を指定すると、その値と一致したときに表示します。`false` も指定できます。

詳細設定を使うときだけ追加項目を見せたい場合に使います。値を消す機能ではありません。

```csharp
[VisibleWhen(nameof(IsAdvanced))]
```

### `EditableWhen`

条件が真のときに編集できます。比較値を指定すると、その値と一致したときに編集できます。`false` も指定できます。

設定値は読めるまま、条件がそろうまで編集だけを止められます。

```csharp
[EditableWhen(nameof(CanEdit))]
```

### `ShowIf`

条件を満たす間だけ項目を表示します。

false との比較には optionalValue を指定します。第2引数に false だけを書くと animate が選ばれます。

```csharp
[ShowIf(nameof(IsReady), optionalValue: false)]
```

### `HideIf`

条件を満たす間は項目を隠します。

false と一致したときに隠すなら、optionalValue と明記します。animate の指定とは別です。

```csharp
[HideIf(nameof(IsReady), optionalValue: false)]
```

### `EnableIf`

条件を満たす間だけ編集できます。

欄を隠したくない場合に使います。条件を満たすまで編集できません。

```csharp
[EnableIf(nameof(IsReady))]
```

### `DisableIf`

条件を満たす間は読み取り専用になります。

ロック中も値を確認できるようにしたい場合に使います。

```csharp
[DisableIf(nameof(IsLocked))]
```

### `ReadOnly`

項目をグレーで表示し、編集できないようにします。

入力欄をロックする指定です。C# からの代入を止めるものではありません。

```csharp
[ReadOnly]
```

### `DisableInPlayMode`

再生中は読み取り専用になります。

実行中に調整させたくない設定を、確認用に残せます。

```csharp
[DisableInPlayMode]
```

### `DisableInEditorMode`

再生中以外は読み取り専用になります。

実行中だけ調整する欄に使います。プレイしていない間も値は確認できます。

```csharp
[DisableInEditorMode]
```

### `HideInPlayMode`

再生中は項目を隠します。

オーサリング時だけ使う欄を、プレイ中の表示から外せます。

```csharp
[HideInPlayMode]
```

### `HideInEditorMode`

再生中以外は項目を隠します。

プレイ中だけ読む値などを、普段の設定画面から外せます。

```csharp
[HideInEditorMode]
```

<a id="conditions-by-context"></a>

## 状況に応じた設定

### `ShowIn`

選択したすべてのオブジェクトが指定したプレハブの種類に該当するときだけ表示します。

バリアントだけで使う項目を区別できます。複数の対象はビット OR で指定します。

```csharp
[ShowIn(PrefabKind.Variant)]
```

### `HideIn`

選択したオブジェクトのうち 1 つでも指定したプレハブの種類に該当すると隠します。

プロジェクト上の Prefab アセットでは隠し、インスタンス側には残したい欄に使います。

```csharp
[HideIn(PrefabKind.PrefabAsset)]
```

### `EnableIn`

選択したすべてのオブジェクトが指定したプレハブの種類に該当するときだけ編集できます。

アセット側だけで編集したい値に使います。インスタンス上でも値は確認できます。

```csharp
[EnableIn(PrefabKind.PrefabAsset)]
```

### `DisableIn`

選択したオブジェクトのうち 1 つでも指定したプレハブの種類に該当すると編集できません。

インスタンスでの編集を止めます。アセット側も止める場合は別のフラグが必要です。

```csharp
[DisableIn(PrefabKind.PrefabInstance)]
```

### `DisallowModificationsIn`

指定した種類のプレハブで欄を編集不可にし、既存のオーバーライドを報告します。

配置ごとの上書きを避けたい設定に使います。既存の上書きを消すための指定ではありません。

```csharp
[DisallowModificationsIn(PrefabKind.PrefabInstance)]
```

### `HideInPrefabAssets`

Project ウィンドウかプレハブモードでプレハブアセットを確認するときに項目を隠します。

配置済みのオブジェクトだけで設定する欄を、Prefab アセットから外せます。

```csharp
[HideInPrefabAssets]
```

### `HideInPrefabInstances`

プレハブのインスタンスでは項目を隠します。

Prefab アセット側で管理する欄を、配置後の表示から外せます。

```csharp
[HideInPrefabInstances]
```

### `HideInPrefabs`

プレハブアセットとそのインスタンスでは項目を隠します。

Prefab に関係しないシーン上のオブジェクトだけに見せたい欄に使います。

```csharp
[HideInPrefabs]
```

### `HideInNonPrefabs`

プレハブアセットでもそのインスタンスでもないオブジェクトでは項目を隠します。

Prefab になっていないオブジェクトから、Prefab 用の設定を隠せます。

```csharp
[HideInNonPrefabs]
```

### `DisableInPrefabAssets`

プレハブアセットでは読み取り専用になります。

Prefab アセット側では値を確認するだけにして、編集を止められます。

```csharp
[DisableInPrefabAssets]
```

### `DisableInPrefabInstances`

プレハブのインスタンスでは読み取り専用になります。

アセット側の設定を読ませつつ、インスタンス上では編集させたくない場合に使います。

```csharp
[DisableInPrefabInstances]
```

### `DisableInPrefabs`

プレハブアセットとそのインスタンスでは読み取り専用になります。

Prefab アセットとインスタンスの両方で編集を止めたい場合に使います。

```csharp
[DisableInPrefabs]
```

### `DisableInNonPrefabs`

プレハブアセットでもそのインスタンスでもないオブジェクトでは読み取り専用になります。

Prefab に属さない場合だけ編集を止めます。値は表示されます。

```csharp
[DisableInNonPrefabs]
```

### `EnableGUI`

セッターのないプロパティなど、通常はグレーで表示する項目を有効にします。

読み取り専用の表示が灰色になるのを避けたいときに使えます。getter に setter を足すものではありません。

```csharp
[EnableGUI]
```

### `ChildGameObjectsOnly`

オブジェクト欄に指定できるのは、表示中の GameObject の子孫だけです。

ルート本人を候補に含めない場合は IncludeSelf を false にします。

```csharp
[ChildGameObjectsOnly(IncludeSelf = false)]
```

### `RequiredListLength`

リストの長さが指定範囲を外れるとエラーを表示します。

可変長を許すなら最小と最大を渡し、固定長にするなら引数を一つだけ渡します。 範囲外ではエラーが表示されますが、リストは自動で変更されません。

```csharp
[RequiredListLength(2, 4)]
```

### `DelayedProperty`

文字列や数値の入力を確定するのは、Enter キーを押したときか入力欄からフォーカスが外れたときです。

単一選択の `ScriptableObject` では、通常のリストや表の `int`・`float`・`string` 欄で、入力を始めてから行が変わった場合に書き込みを止めます。入力欄に「Not saved」と出たら、行を選び直してください。対応する欄は複数の対象を選ぶと読み取り専用になります。

```csharp
[DelayedProperty]
```

### `Wrap`

数値が範囲を外れると反対側から数え直します。範囲が (0, 360) なら 370 は 10 になります。

角度のように、上限を越えた分を下限側へ回したい値に向きます。

```csharp
[Wrap(0, 360)]
```

### `OnInspectorInit`

インスペクターを組み立てるときに 1 回実行します。メソッドに付けるとそのメソッドを、フィールドやプロパティに付けると指定したメソッドか `@` 式を実行します。

引数なしなら、初期化時に呼びたいメソッドそのものに付けられます。

```csharp
[OnInspectorInit]
```

### `OnInspectorDispose`

インスペクターのパネルが外れたときに実行します。メソッドに付けるとそのメソッドを、フィールドやプロパティに付けると指定したメソッドか `@` 式を実行します。

Inspector を閉じるなど、表示が破棄されたときに片付けたい処理を登録できます。

```csharp
[OnInspectorDispose]
```

### `OnStateUpdate`

項目を表示している間は毎秒約 10 回、メソッドか `@` 式を実行します。

表示状態を更新する処理に使います。ゲームの Update を置き換えるものではありません。

```csharp
[OnStateUpdate(nameof(UpdatePreview))]
```

### `CustomContextMenu`

項目の右クリックメニューに選択肢を追加します。

よく使う操作を欄の右クリックメニューに置けます。処理にはメソッド名を指定します。

```csharp
[CustomContextMenu("Reset preview", nameof(ResetPreview))]
```

### `Searchable`

インスペクター、リスト、表に検索欄を追加し、検索語に一致しない項目や行を隠します。

項目の多い Inspector で、手でスクロールして探す手間を減らせます。

```csharp
[Searchable]
```

### `EnumPaging`

列挙値を前後に切り替えるボタンを表示します。

前後の候補を順に試したい列挙値に使います。列挙型の定義は変わりません。

```csharp
[EnumPaging]
```

### `ColorPalette`

Color の欄に色見本を並べて選べるようにします。パレットは Project Settings > BoiledInspector で編集します。

よく使う色を候補から選びたい Color フィールドに付けます。

```csharp
[ColorPalette]
```

### `AssetList`

フィールドの型に合うプロジェクト内のアセットを選べます。オブジェクト欄ではドロップダウン、リストでは該当する全アセットのチェックリストを表示します。

候補の探索範囲を絞る場合は Path を指定します。アセットの配置は変わりません。

```csharp
[AssetList(Path = "Assets/Items")]
```

### `AssetSelector`

オブジェクト欄の横にボタンを追加します。押すと型に合うアセットの一覧と検索欄を表示します。

選択対象を間違えやすい画面では、一覧に固有の見出しを付けられます。

```csharp
[AssetSelector(DropdownTitle = "Choose an item")]
```

### `CustomValueDrawer`

クラス内の IMGUI メソッド `T Draw(T value, GUIContent label)` で値を描画します。戻り値は編集後の値です。

星など、標準の入力欄に置き換えたい独自描画をメソッドで指定します。

```csharp
[CustomValueDrawer(nameof(DrawRating))]
```

### `ShowDrawerChain`

レイアウトのデバッグ用に、項目に適用中の属性とドロワーを表示します。

複数の属性を組み合わせた欄で、どの描画処理が選ばれたかを調べるときに使います。

```csharp
[ShowDrawerChain]
```

### `DisableContextMenu`

項目の右クリックメニューを無効にします。

欄のコンテキストメニューを出したくない場合に使います。編集を止める指定とは別です。

```csharp
[DisableContextMenu]
```

### `HideInInlineEditors`

オブジェクトを `InlineEditor` 内に表示している間は項目を隠します。

参照先をその場で表示するときは省き、単体の Inspector では表示させたい欄に使います。

```csharp
[HideInInlineEditors]
```

### `ShowInInlineEditors`

オブジェクトを `InlineEditor` 内に表示している間だけ項目を表示します。

参照元からその場で確認する場合だけ必要な欄を出せます。

```csharp
[ShowInInlineEditors]
```

### `DisableInInlineEditors`

オブジェクトを `InlineEditor` 内に表示している間は項目を隠さずに無効にします。

参照元から欄を見せつつ、編集は単体の Inspector で行わせたい場合に使います。

```csharp
[DisableInInlineEditors]
```

<a id="values"></a>

## 値

### `MinValue`

数値が下限を下回らないようにします。

Inspector での数値入力に下限を設けます。実行時にコードから入る値は別に検証します。

```csharp
[MinValue(0)]
```

### `MaxValue`

数値が上限を超えないようにします。

入力する数値の上限に使います。下限もあるなら MinValue と組み合わせられます。

```csharp
[MaxValue(100)]
```

### `Required`

オブジェクト参照がないときや文字列が空のときにエラーを表示します。

未設定の欄に何を入れるか、警告文で具体的に伝えられます。値を自動で補う機能ではありません。

```csharp
[Required("Choose an icon.")]
```

### `ValidateInput`

検証結果が偽のときにメッセージを表示します。`Condition` には値を受け取るメソッドの名前か、`$value` を参照できる `@` 式を指定します。

式の $value で欄の値を参照できます。エラーの理由と直し方を短く添えると便利です。

```csharp
[ValidateInput("@$value % 5 == 0", "Use a multiple of five.")]
```

### `OnValueChanged`

インスペクターで値を変更した後にメソッドを呼びます。

入れ子の値の編集も通知先に届けたい場合は includeChildren を有効にします。

```csharp
[OnValueChanged(nameof(RebuildPreview), includeChildren: true)]
```

### `ShowInInspector`

シリアライズしないフィールドやプロパティをインスペクターに表示します。

計算結果などを Inspector から確認できます。属性を付けるだけで保存対象にはなりません。

```csharp
[ShowInInspector]
```

### `Toggle`

ネストしたオブジェクトの bool フィールドかプロパティで、操作欄を表示したまま有効と無効を切り替えます。

オブジェクト内の bool を使い、その設定を使うかどうかを見出しで切り替えます。

```csharp
[Toggle(nameof(Bonus.active))]
```

### `InlineProperty`

クラスや構造体の子項目を折りたたまずにその場に表示します。

小さな値のまとまりを開閉せずに編集したいときに使います。

```csharp
[InlineProperty]
```

### `DisplayAsString`

値をプレーンテキストで表示します。

入力欄の代わりに文字列で値を示します。識別子など、変更させたくない欄に向きます。

```csharp
[DisplayAsString(false)]
```

<a id="drawing"></a>

## 描画

### `PropertyRange`

数値をスライダーで表示します。上下限にはそれぞれ定数、メンバー、`@` 式を指定できます。

数値欄を範囲付きスライダーで編集します。上下限は固定値か、同じ対象のメンバーや式から求められます。

```csharp
[PropertyRange(0, 10)]
```

### `MinMaxSlider`

Vector2 または Vector2Int の範囲を 2 つのつまみで指定します。x が下限、y が上限です。

`Vector2` または `Vector2Int` の2成分を、最小値と最大値の組として編集します。`ShowFields` を指定すると数値欄も表示します。

```csharp
[MinMaxSlider(0, 20, true)]
```

### `ProgressBar`

上下限の間で数値に応じて伸びるバーを表示します。ドラッグすると値を変更できます。

数値を指定範囲のバーで表示し、バーを操作して値を変えられます。表示だけにしたい場合は、別途読み取り専用にします。

```csharp
[ProgressBar(0, 100)]
```

### `EnumToggleButtons`

列挙値ごとにボタンを並べます。`[Flags]` 付きの列挙型では複数選べます。

列挙値をボタンで選びます。フラグ付きの列挙型では複数のフラグを選べます。

```csharp
[EnumToggleButtons]
```

### `ToggleLeft`

bool のチェックボックスをラベルの前に置きます。

`bool` 欄でチェックボックスをラベルの左に置きます。値の扱いは変わりません。

```csharp
[ToggleLeft]
```

### `MultiLineProperty`

文字列の入力欄を指定した行数で表示します。

文字列を複数行の入力欄にします。行数は表示の高さを指定するもので、入力できる行数の上限ではありません。

```csharp
[MultiLineProperty(4)]
```

### `FilePath`

選んだファイルのパスを文字列に入れる参照ボタンを追加します。既定ではプロジェクトフォルダーからの相対パスです。

文字列欄からファイルを選び、そのパスを保存します。選択ダイアログで対象とする拡張子は `Extensions` で指定できます。

```csharp
[FilePath(Extensions = "txt,md")]
```

### `FolderPath`

選んだフォルダーのパスを文字列に入れる参照ボタンを追加します。既定ではプロジェクトフォルダーからの相対パスです。

文字列欄からフォルダーを選ぶと、既定では相対パスを保存します。絶対パスを保存するには `AbsolutePath` を指定してください。

```csharp
[FolderPath]
```

### `InlineButton`

フィールドの後ろにメソッドを呼ぶ小さなボタンを追加します。

欄の横にボタンを置き、押したときに指定のメソッドを実行します。`ShowIf` でボタンの表示条件を指定できます。

```csharp
[InlineButton(nameof(NextName), "Next")]
```

### `AssetsOnly`

オブジェクト欄にはアセットだけを指定でき、シーン内のオブジェクトは指定できません。

オブジェクト参照欄をプロジェクトのアセットに限定します。シーン上のインスタンスは割り当てられません。

```csharp
[AssetsOnly]
```

### `SceneObjectsOnly`

オブジェクト欄にはシーン内のオブジェクトだけを指定でき、アセットは指定できません。

オブジェクト参照欄をシーンのオブジェクトに限定します。Prefabアセットは割り当てられません。

```csharp
[SceneObjectsOnly]
```

### `HideMonoScript`

クラスに付けるとインスペクターの先頭の Script 欄を隠します。

型に付けるとInspectorの `Script` 欄を隠します。スクリプト参照そのものは変えません。

```csharp
[HideMonoScript]
```

### `DetailedInfoBox`

クリックして展開すると長い説明を読めるメッセージボックスを表示します。

短い案内と、クリックして開く詳しい説明を表示します。`VisibleIf` で案内全体の表示条件を指定できます。

```csharp
[DetailedInfoBox("操作方法", "項目を選んで保存します。")]
```

### `PreviewField`

オブジェクト欄の横か下にサムネイルを表示します。左寄せ、中央揃え、右寄せを選べます。

オブジェクト参照欄にプレビューを添えます。プレビューの表示は参照先からUnityが取得できる内容に依存します。

```csharp
[PreviewField(56)]
```

### `InlineEditor`

オブジェクト欄の下に参照先のインスペクターを表示します。

参照先のInspectorをその場で開いて編集できます。同じ対象をたどり続ける循環参照や深すぎる入れ子は開きません。

```csharp
[InlineEditor(Expanded = true)]
```

### `OnCollectionChanged`

インスペクターでリストの要素を追加、削除、移動した後にメソッドを呼びます。

対応するコレクションで要素の追加・削除・並べ替えなどを行ったとき、指定のメソッドを呼びます。実行時の変更を監視する属性ではありません。

```csharp
[OnCollectionChanged(nameof(CountChange))]
```

### `TypeFilter`

`[SerializeReference]` のフィールドで、型の選択肢を指定した取得元が返す型に絞ります。

`[SerializeReference]` 欄の型選択に出す候補を絞ります。指定先には候補となる型を返すメンバーを用意します。

```csharp
[TypeFilter(nameof(RoundShapes))]
```

### `Unit`

保存時の基本単位と表示単位を換算し、表示単位で数値を確認、編集できます。

数値の単位を表示します。基準単位と表示単位を分ければ、メートルで保存した値をセンチメートルで編集できます。

```csharp
[Unit(Units.Meter, Units.Centimeter)]
```

### `HideReferenceObjectPicker`

`[SerializeReference]` のフィールドに値が入っている間は型を選ぶ行を隠します。

`[SerializeReference]` 欄で値が割り当て済みのときに、型ピッカーを隠します。中の値を読み取り専用にする属性ではありません。

```csharp
[HideReferenceObjectPicker]
```

### `Tag`

文字列の欄を Unity の Tag ドロップダウンで表示します。

文字列欄でUnityのタグを選びます。選んだタグ名が文字列として保存されます。

```csharp
[Tag]
```

### `Layer`

int の欄を Unity の Layer ドロップダウンで表示します。

整数欄でUnityのレイヤーを1つ選びます。保存するのはレイヤー番号で、`LayerMask` ではありません。

```csharp
[Layer]
```

### `Scene`

プロジェクト内のシーンをドロップダウンから選べます。文字列にはパスか名前、int にはビルドインデックスが入ります。

シーンを一覧から選びます。文字列欄にはアセットパス、整数欄には有効なシーンのビルドインデックスを保存します。

```csharp
[Scene]
```

<a id="methods"></a>

## メソッド

### `Button`

ボタンを押すとメソッドを呼び、`DrawResult` が偽でない限り戻り値を表示します。`DirtyOnClick` を偽にすると Undo の自動登録と変更済みのマークを省きます。

ボタンを押すと付けたメソッドを実行します。名前や高さを指定でき、戻り値の表示は `DrawResult` で切り替えられます。

```csharp
[Button("Reset Defaults")]
```

### `OnInspectorGUI`

メソッドに付けるとインスペクター内で IMGUI として呼びます。フィールドやプロパティに付けると描画の前後に指定したメソッドを呼びます。

Inspector内で独自のIMGUI描画を行います。メソッドに直接付けるか、欄の前後で実行する描画メソッドを指定します。

```csharp
[OnInspectorGUI]
```

<a id="collections"></a>

## コレクション

### `ListDrawerSettings`

リストや配列の表示方法を設定します。

リストの開閉やページ分割、追加・削除・並べ替えなどの操作を設定します。操作の有無はInspector内の編集に作用します。

```csharp
[ListDrawerSettings(Expanded = true, NumberOfItemsPerPage = 5)]
```

### `TableList`

クラスや構造体のリストを、メンバーごとに列を分けた表で表示します。

リストや配列の要素を行として並べ、要素のフィールドを列に表示します。要素の一覧を表で比較・編集したいときに使います。

```csharp
[TableList(AlwaysExpanded = true)]
```

### `TableColumnWidth`

`TableList` でメンバーの列幅を指定します。

`TableList` の要素側のフィールドに付け、列の初期幅とサイズ変更の可否を指定します。幅はピクセル数です。

```csharp
[TableColumnWidth(70, Resizable = false)]
```

### `HideInTables`

`TableList` の列からメンバーを除きます。

フィールドを `TableList` の列から除きます。表以外の描画や、値の保存には影響しません。

```csharp
[HideInTables]
```

### `TableMatrix`

2 次元配列とジャグ配列を表で編集できます。表が 256 マスを超えると、1 ページに最大 8 列 × 20 行を表示します。

対応する2次元配列を行列で表示します。各セルの値を編集でき、表の向きや行の高さも指定できます。

```csharp
[TableMatrix(HorizontalTitle = "Defender", VerticalTitle = "Attacker", RowHeight = 22)]
```

### `DictionaryDrawerSettings`

`SerializableDictionary` の表示方法を設定します。

対応する辞書のキーと値の見出しを変えたり、読み取り専用にしたりできます。この属性だけでUnityが辞書を保存できるようにはなりません。

```csharp
[DictionaryDrawerSettings(KeyLabel = "Stat", ValueLabel = "Multiplier")]
```

<a id="choices"></a>

## 選択肢

### `ValueDropdown`

メンバーや式が返す候補をドロップダウンに表示します。値をそのまま返すか、表示名を付けるなら `ValueDropdownItem` を返します。候補が10万件を超えると列挙を打ち切り、それまでに取得した候補も破棄します。取得元で候補を絞ってください。表示名に `/` を入れるとサブメニューに分かれます。64階層を超える候補はサブメニューに分けず、元の表示名のまま一覧に並べます。Unity がシリアライズするリストと配列では、`DrawDropdownForListElements` で行の候補選択を、`DisableListAddButtonBehaviour` で追加時の候補選択を個別に設定できます。`AppendNextDrawer` と `DisableGUIInAppendedDrawer` を併用すると通常の欄を表示したまま、候補から選ぶときだけ値を変更できます。

メンバーや式から取得した候補を欄の値として選べます。候補の型は欄の型に合わせてください。表示名と保存値を分けるには `ValueDropdownItem<T>` を使います。複数のオブジェクトを選択しているときは、`[SerializeReference]` の欄を候補から変更できません。候補を選んでリストに行を追加する場合も、対象を1つだけ選んでください。

```csharp
[ValueDropdown(nameof(AvailableAbilities))]
```

<a id="groups"></a>

## グループ

### `HorizontalGroup`

項目を横に並べます。

同じグループパスを指定した項目を横に並べます。幅の指定は0 なら空き幅を分け、0 より大きく 1 以下なら行幅に対する割合、1 より大きければピクセル数です。

```csharp
[HorizontalGroup("Speed", 0.4f)] public float walk;
[HorizontalGroup("Speed")] public float run;
```

### `VerticalGroup`

項目を縦に並べます。横並びのグループ内で 1 列にまとめるときに使えます。

同じパスの項目を上から順に並べます。`HorizontalGroup` の下に `Stats/Left` のようなパスで置くと、横並びの中で複数の項目を一列にまとめられます。

```csharp
[HorizontalGroup("Stats"), VerticalGroup("Stats/Left")] public int hp;
[VerticalGroup("Stats/Left")] public int armor;
[VerticalGroup("Stats/Right")] public int attack;
```

### `BoxGroup`

見出しと枠のあるボックスに項目をまとめます。

いくつかの項目を枠で囲み、同じ見出しの下に並べます。見出しを外したいときは `showLabel: false` を指定します。

```csharp
[BoxGroup("Combat")] public int hp;
[BoxGroup("Combat")] public int attack;
```

### `FoldoutGroup`

折りたためるボックスに項目をまとめます。

普段は触らない設定を折りたたんでおけます。第2引数に `true` を渡すと、最初に表示したときに開きます。

```csharp
[FoldoutGroup("Advanced", true)] public float friction;
[FoldoutGroup("Advanced")] public float bounce;
```

### `TitleGroup`

共通の見出しの下に項目をまとめます。

同じ見出しの下に項目をまとめます。補足が要るときは、第2引数にサブタイトルを指定できます。

```csharp
[TitleGroup("Rewards", "Granted after a win")] public int gold;
[TitleGroup("Rewards")] public int experience;
```

### `TabGroup`

項目をタブに分けます。グループのパスが同じでタブ名が異なる項目は同じタブバーに並びます。

第1引数が同じ項目でタブバーを共有し、第2引数で開くタブを指定します。たとえば同じ敵データの戦闘設定と報酬設定を別々に表示できます。

```csharp
[TabGroup("Enemy", "Combat")] public int hp;
[TabGroup("Enemy", "Rewards")] public int gold;
```

### `ToggleGroup`

ボックスの見出しに同じクラスの bool メンバーをチェックボックスとして表示します。オフの間はグループ内の項目を編集できません。

同じクラスでシリアライズする `bool` フィールドを見出しのチェックボックスにします。オフの間は、グループ内の項目が見えていても編集できません。

```csharp
[ToggleGroup(nameof(useLimits), "Limits")] public bool useLimits;
[ToggleGroup(nameof(useLimits))] public int maximum;
```

### `ButtonGroup`

メソッドのボタンを横に並べます。`Button` でラベルや高さを指定できます。

同じグループ名を付けたメソッドをボタンにして、横に並べます。`Button` を重ねるとボタンのラベルや高さを指定できます。

```csharp
[ButtonGroup("Tools")] void Refresh() { }
[ButtonGroup("Tools"), Button("Reset")] void ResetValues() { }
```

### `ResponsiveButtonGroup`

メソッドのボタンを並べ、インスペクターが狭いときは次の行に折り返します。

同じグループ名のボタンを並べ、収まらなければ次の行に折り返します。`MinButtonWidth` で折り返しを判断するボタンの最小幅を指定できます。

```csharp
[ResponsiveButtonGroup("Tools", MinButtonWidth = 110f)] void Import() { }
[ResponsiveButtonGroup("Tools", MinButtonWidth = 110f)] void Export() { }
```

### `ShowIfGroup`

条件を満たす間だけグループ全体を表示します。

条件を満たす間だけグループ全体を表示します。グループ名と条件のメンバー名が異なるときは `Condition` を指定し、他の項目は同じグループ名でまとめます。

```csharp
public bool useOverrides;
[ShowIfGroup("Overrides", Condition = nameof(useOverrides))] public float gravity;
[ShowIfGroup("Overrides")] public float drag;
```

### `HideIfGroup`

条件を満たす間はグループ全体を隠します。

条件を満たしたときにグループ全体を隠します。上書きを有効にしている間は既定値の欄を隠す、といった使い方ができます。

```csharp
public bool useOverrides;
[HideIfGroup("Defaults", Condition = nameof(useOverrides))] public float defaultGravity;
[HideIfGroup("Defaults")] public float defaultDrag;
```

<a id="serialization"></a>

## シリアライズ

### `KSerializeField`

Unity が保存しない `Dictionary`、`HashSet`、タプル、null 許容型の値を型を変えずに保存します。フィールドを持つ MonoBehaviour、ScriptableObject、`[Serializable]` クラスに `partial` を付けると、ソースジェネレーターが基底クラスにかかわらずそのクラスの `KSerializedData` に保存する処理を追加します。追加できない場合、Unity オブジェクトではコンパイルエラーになり、保存されない欄にはインスペクターで印が付きます。Project Settings > BoiledInspector の Compile-Time Checks を有効にすると、このクラスをインラインで保持する Unity のシリアライズ対象フィールドでコンパイルエラー KI0005 が出ます。`KSerializedMonoBehaviour` か `KSerializedScriptableObject` を継承する方法と、`KSerialization` を直接呼ぶ方法もあります。`[NonSerialized]` と併用してください。Unity も保存すると二重に保存され、後から読み込む BoiledInspector の値が優先されます。描画は常に BoiledInspector が担当し、`[DrawWithUnity]` は適用されません。

Unity がそのまま保存できない `Dictionary` などを元の型で保存します。例のフィールドは `partial` な `MonoBehaviour` 内に置き、Unity との二重保存を避けるため `[NonSerialized]` を併用します。製品で Prefab や Variant に継承させる値は、Unity 標準のシリアライズを使ってください。

```csharp
[KSerializeField, System.NonSerialized]
public System.Collections.Generic.Dictionary<string, int> prices = new();
```

### `ExperimentalPrefabSerialization`

実験機能のプレハブ保存形式を、属性を付けたクラスで試します。

既存のデータを変換する属性ではありません。試す前にバックアップを取り、プロジェクトのコピーを使ってください。本番データには使わないでください。

### `ShowSerializedData`

型の `KSerializedData` に入っている JSON とオブジェクト参照をインスペクターの末尾に読み取り専用で表示します。

保存した JSON と Unity オブジェクトの参照一覧を、インスペクターの末尾に読み取り専用で表示します。保存結果を調べたい型に付けます。

```csharp
[ShowSerializedData]
public sealed class Catalog : KSerializedScriptableObject
{
    [KSerializeField, System.NonSerialized]
    public System.Collections.Generic.Dictionary<string, int> prices = new();
}
```

<a id="handing-back-to-unity"></a>

## Unity標準の描画

### `DrawWithUnity`

BoiledInspector の属性の代わりに Unity 標準のインスペクターか入力欄を使います。メンバーに付けた場合は Unity がシリアライズするものだけが対象です。`[KSerializeField]` のフィールドは常に BoiledInspector が描画します。

型に付けると Unity 標準のインスペクターに戻し、フィールドに付けるとその欄だけ標準の入力欄を使います。フィールド単位の指定は Unity が保存する欄が対象で、`[KSerializeField]` には効きません。

```csharp
[DrawWithUnity, UnityEngine.Range(0f, 1f)] public float volume;
```

<a id="inspector-lifetime"></a>

## インスペクターのライフサイクル

### `OnInspectorDestroy`

パネルが外れるタイミングとは別に、BoiledInspectorEditor の破棄時に対象オブジェクトの引数なしメソッドを呼びます。

BoiledInspector が作ったエディタが破棄されるときに、対象の引数なしメソッドを呼びます。パネルの取り外しとは別で、ウィンドウを閉じた直後に呼ばれるとは限りません。

```csharp
[OnInspectorDestroy] void ReleasePreview() { }
```

<a id="more"></a>

## その他

### `OnInspectorDisable`

パネルが外れるタイミングとは別に、BoiledInspectorEditor の無効化時に対象オブジェクトの引数なしメソッドを呼びます。

BoiledInspector が作ったエディタが無効になったときに、対象の引数なしメソッドを呼びます。インスペクターのプレビューなど、一時状態の後片付けに使えます。GameObject の無効化を監視する属性ではありません。

```csharp
[OnInspectorDisable] void StopPreview() { }
```

### `RequiredIn`

指定した種類のプレハブで、シリアライズ対象の値が未設定なら報告します。

指定した Prefab の種類に該当するオブジェクトで、シリアライズされた文字列や参照が空のときにエラーを表示します。複数を選択している場合は、対象のうち何件が未設定かも分かります。

```csharp
[RequiredIn(PrefabKind.PrefabAsset)] public UnityEngine.GameObject muzzle;
```

<a id="abstract-base-classes"></a>

## 抽象基底クラス

### `BoiledInspector`

BoiledInspector の属性に共通する抽象基底クラスです。

コンポーネントやフィールドに直接付ける属性ではありません。

### `Condition`

表示・編集条件の属性が継承する抽象基底クラスです。

直接は付けません。使用する場面に応じて VisibleWhen や EditableWhen を選びます。

### `PropertyGroup`

項目をまとめる属性が継承する抽象基底クラスです。

直接は付けません。並べ方に応じて HorizontalGroup や BoxGroup を選びます。

通常の属性 115 種類、実験機能 1 種類、抽象基底クラス 3 種類。

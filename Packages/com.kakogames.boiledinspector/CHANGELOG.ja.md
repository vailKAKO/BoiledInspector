# 変更履歴

[English](CHANGELOG.md)

## [0.1.2] - 2026-12-16

- Unity 6.0 から 6.2 で、アニメーション付きのリスト並べ替え中に行がリストの外にはみ出さないようにしました。Unity 2022.3 と同じ方法で描画範囲を制限します。
- Unity の標準プロパティメニューを開くときは、バージョン番号ではなく Unity 側のメソッドの引数を見て、旧形式のメニューに必要な処理を選ぶようにしました。
- Unity 2023.1 と 2023.2 の列挙型フィールド、および Unity 2023.2 の日本語ラベル付きトグルで、実際の入力欄が表示されたときに行が 1 ピクセルずれる問題を修正しました。
- Unity 6.5 以降では、オブジェクト参照、Hierarchy、編集プレビューの処理に Unity の `EntityId` を使うようにしました。既存のデータ形式は変わりません。
- Unity 6.5 以降の新しい `HelpBox` レイアウトでも、従来のアイコンと文字のスタイルを使うようにしました。


## [0.1.1] - 2026-12-16

- Unity 2022.3.62f1 に対応し、Package Manager が参照する最低バージョンを更新しました。
- Unity 2022.3 で、`[SceneObjectsOnly]` の欄に Prefab アセットをドラッグしたときに、受け入れ可能な表示が出ないようにしました。
- 組み立てが完了したインスペクターを付け直しても、保留中の項目がなければ組み立て処理を再開しないようにしました。
- インスペクター内のメッセージに、SVG のインポーターを必要としない画像を使うようにしました。
- Unity 2022.3 で、アニメーション付きのリスト並べ替え中に行がリストの外にはみ出さないようにしました。

## [0.1.0] - 2026-12-16

最初の動作版です。

### 属性と操作

- `ValueDropdown` は複数選択で全対象に共通する候補だけを表示し、確定時にも候補と現在の値を確かめます。リストの重複と整数の丸めによる誤判定を修正し、代入できない値で空の行を残さないようにしました。
- 長さが異なる複数のリストは、一括で長さや順序を変えられないようにしました。同じリストが複数の対象に共有されている場合の二重削除と、セット内の要素を編集して検索や削除ができなくなる問題も防ぎます。
- フラグや範囲を複数選択で編集しても、指定していないビットや反対側の値は対象ごとに残ります。子やシーン内のオブジェクトに絞る欄では、既存の参照を自動では消しません。
- 保存データに不正な数値がある場合や、循環参照のために保存を打ち切る場合に、すでにある保存データを保持します。`[KSerializeField]` を付けても保存できない `readonly` の欄には、その理由を表示して編集できないようにします。
- `RequiredIn` は指定した種類のプレハブで値の未設定を検出します。`DisallowModificationsIn` は対象の欄を編集できなくし、すでにあるオーバーライドを報告します。値は自動で元に戻しません。
- `ValueDropdown` に `OnlyChangeValueOnConfirm`、`DropdownWidth`、`DropdownHeight` を追加しました。確定時に1回だけ反映する設定と、ポップアップの最小幅・最小高さを指定できます。
- `ShowIf` と `EnableIf` に加え、`VisibleWhen` と `EditableWhen` を使えるようにしました。新しい 2 つの属性では、第 2 引数が bool でも常に比較する値として扱います。既存の宣言の意味は変わりません。
- `Toggle` は入れ子のオブジェクトの bool メンバーを見出しのスイッチに使います。中身の開閉は別に操作できます。
- `PrefabKind` に応じて表示や編集を切り替える `ShowIn`、`HideIn`、`EnableIn`、`DisableIn` を追加しました。
- Unity がシリアライズするリストと配列では、`ValueDropdown` で通常の入力欄を使う設定（`DrawDropdownForListElements = false`）と通常の追加処理を使う設定（`DisableListAddButtonBehaviour = true`）を別々に指定できます。
- **コードの変更が必要な場合があります。** `ShowIf` と `HideIf` の第 2 引数に名前を付けずに bool を渡すと、アニメーションの指定になります。値を比較する場合は再コンパイル前に `optionalValue: false` または `optionalValue: true` と書いてください。アニメーションの指定にかかわらず表示はすぐに切り替わります。
- `ValueDropdown` の候補の取得元は名前付き引数 `ValuesGetter` で変更できます。候補を選ぶボタンを追加したときに通常の入力欄だけを無効にすることもできます。
- ボタンを押すと対象ごとに直近の戻り値が表示されます。`DrawResult = false` で非表示にできます。`DirtyOnClick = false` を指定すると、Undo への登録、変更済みのマーク、プレハブのオーバーライドの記録を自動で行いません。`Name` と `ButtonHeight` も名前付き引数で指定できます。
- `ButtonGroup` と `ResponsiveButtonGroup` だけでメソッドがボタンになります。`Button` で指定した名前や高さがあればそちらを優先します。`ButtonGroup` は順序を指定する引数にも対応します。
- `DisableInInlineEditors` を付けると、インラインエディタ内で項目を表示したまま編集を無効にできます。

### 外観と描画

- ライトとダークの両テーマで、グループの縦線は無彩色、タイトルやタブのアクセントは青緑色にしました。メッセージの色は重要度ごとに変わります。件数表示を小さくし、進捗バーを細くしました。
- 進捗バーに指定した色を、従来の既定値と同じ RGB でも保持するよう修正しました。長い数値はバーの隣に表示幅を確保します。
- ライトテーマの指定でインスペクターやウィンドウのルートに簡易表示用のレイアウトが適用される問題を修正しました。両テーマで簡易表示と入力欄の位置が一致することを確認しました。
- カスタムエディタのない MonoBehaviour と ScriptableObject に使うインスペクターを UI Toolkit で実装しました。
- ラベル：`LabelText`、`LabelWidth`、`HideLabel`、`SuffixLabel`、`PropertyTooltip`
- 装飾：`Title`、`InfoBox`、`GUIColor`、`PropertySpace`、`Indent`、`PropertyOrder`
- 条件：`ShowIf`、`HideIf`、`EnableIf`、`DisableIf`、`ReadOnly` と再生中・編集中に使う属性
- 値：`MinValue`、`MaxValue`、`Required`、`ValidateInput`、`OnValueChanged`、`ShowInInspector`、`InlineProperty`、`DisplayAsString`
- メソッド：`Button`、`OnInspectorGUI`
- コレクション：`ListDrawerSettings`、`TableList`、`TableColumnWidth`、`HideInTables`
- `ValueDropdown` で候補を検索できるポップアップを開けます。
- 入力欄と表示：`PropertyRange`、`MinMaxSlider`、`ProgressBar`、`EnumToggleButtons`、`ToggleLeft`、`MultiLineProperty`、`FilePath`、`FolderPath`、`InlineButton`、`PreviewField`、`InlineEditor`、`AssetsOnly`、`SceneObjectsOnly`、`DetailedInfoBox`、`HideMonoScript`
- `[SerializeReference]` フィールドに型の選択欄を追加しました。`TypeFilter` で候補を絞れます。
- 引数を取るメソッドをボタンで呼び出せます。
- コレクションの変更時に `OnCollectionChanged` を呼び出します。
- Project Settings に設定ページを追加しました。

### 初回表示とスクロール

- 最初にインスペクターの見える範囲を作り、残りはその後のフレームに分けて作ります。
- 表のセルは簡易表示にし、ポインターかキーボードのフォーカスがその行に移ると入力欄に切り替えます。
- 数値、文字、列挙型、チェックボックスは入力欄と同じ位置に簡易表示し、操作する段階で入力欄に切り替えます（`BoiledInspectorSettings.UseLightFields`）。
- 行を操作するまではドラッグ用のつまみと削除マークを行自体に描画します。
- ウィンドウの下端から 1 画面分以上離れた項目は、操作がないときかスクロールで近づいたときに作ります。
- 初回表示の範囲を見積もるためのサイズはスクリプトの再読み込み後も保持します。
- ベンチマークを `Tests/Benchmark` に、測定結果を `docs/benchmark.ja.md` にまとめました。
- `InspectorProbe` は任意のプロジェクトでオブジェクトやアセットの初回表示と再描画にかかる時間を測ります。
- 横並びのグループで 1 つの欄を簡易表示から入力欄に切り替えると、隣の列が数ピクセルずれる問題を修正しました。
- まだ作っていない範囲へスクロールすると、半画面分の先読みのうち移動した分を毎フレーム補います。ホイールでスクロールしている間も表示範囲に空白が出ないようにしました。メンバーや行が 24 件を超えて連続する箇所はブロックに分け、長いインスペクターでも 1 回の処理量を抑えます。`ScrollBenchmark` で Unity 標準のインスペクターと比較しました（`docs/benchmark.ja.md`）。
- `InspectorProbe.MeasureScroll` / `StartScroll` と `ScrollBenchmark` ではスクロール中の処理時間の内訳をフレームごとに確認できます。
- チェックボックスの簡易表示を 4 要素から 1〜2 要素に減らしました。`LightInlineRow` で単独の横並びグループの階層を減らし、空の列のコールバックを省きました。`RowChrome` はメッシュを直接描き、表示範囲外の `IMGUIContainer` は描画対象から外します。
- スクロール中はポインターが重なっても入力欄への切り替えを延期し（`InspectorTree.IsScrolling`）、停止中のポインターの下を通過しただけで入力欄を作らないようにしました。バックグラウンドの処理量を 1 回あたり `6` 単位に減らし、操作中は画面外の先読みを一時停止します。`Pump` と `FillVisibleArea` は 1 フレームあたりの処理回数の制限を共有します。

### ウィンドウと拡張 API

- `KEditorWindow` は自身の属性からウィンドウを描画します。フィールドをファイルに保存し、開き直したときやスクリプトの再読み込み後、再起動後に復元します。既定の保存先はユーザー別の `UserSettings/BoiledInspector/Windows/` です。`WindowDataPath` をオーバーライドし、たとえば `ProjectSettings/` に保存するとチームで状態を共有できます。`SaveWindowData` / `LoadWindowData` の変更や、`SavesWindowData` による保存の無効化もできます。`KMenuEditorWindow` は同じ方法で選択中のページを保存します。
- `KMenuEditorWindow` では左側の折りたたみ式ツリーで項目を検索し、右側に Unity のアセットや通常の C# オブジェクトの詳細を表示できます。
- `[Button]` の引数にシリアライズ可能なクラスや構造体、配列、`List<T>`、`Nullable<T>` を指定し、ボタンの枠内で編集できます。最上位のクラスと構造体は展開した状態で表示します。編集できない型は値を読み取り専用のテキストで表示します。
- 独自のグループを作るには `PropertyGroupAttribute` を継承し、エディタ用のアセンブリに `AttributeGroupDrawer<T>` を実装します。パスを指定すると組み込みグループの内側にも外側にも配置できます。
- `[Serializable]` のクラスや構造体にグループ属性を付けると、インスペクターの対象、入れ子のフィールド、リスト要素のどこでも、その型の全メンバーがグループに入ります。型を格納するフィールド自体はグループに含めなくなりました。
- 独自のドロワー、デコレーター、グループドロワーは、クラスごとに 1 回だけコンパイルしたコンストラクター呼び出しで生成します。
- 拡張 API：`AttributeDrawer<T>`、`AttributeDecorator<T>`、`InspectorMember`
- `AttributeDrawer` と `AttributeDecorator` に `Order` を追加しました。デコレーターは昇順に適用し、同じ項目に複数のドロワーがある場合は最初にその項目を受け付けたものが描画します。
- `AttributeProcessor` でコードから属性を追加・変更できます。`KGUI` はインスペクター内で IMGUI を使うための補助機能です。
- `[OnInspectorDisable]` はインスペクターのエディタの `OnDisable` で実行します。選択変更時は Disable、Destroy、Dispose、次の Init の順です。ウィンドウを閉じるときは Dispose だけ、スクリプトを再読み込みするときは Dispose、Disable、Init の順です。
- `[OnInspectorDestroy]` はエディタが破棄されるときに、`[OnInspectorDispose]` は要素がパネルから外れるときに実行します。

### Hierarchy

- *Project Settings > BoiledInspector > Hierarchy* の設定はすべて既定でオフです。各行のアクティブ状態の切り替え、コンポーネントのアイコン、ツリーの接続線、行の区切り、1 行おきの背景色を設定できます。
- *GameObject > BoiledInspector* から作成した見出しや区切りを削除しても子オブジェクトは残ります。削除には Unity の公開コマンドイベントを使い、コンテキストメニューの Delete だけはリフレクションで 1 回検索します。将来の Unity で名前が変わった場合は警告を 1 回表示して Unity 標準の動作に戻ります。
- 見出しと区切りはビルドや再生時に除外するか残すかを選べます。`HierarchyDecorationHandling.RemoveInBuild` はビルドからだけ除外して再生中は残します。
- Hierarchy の装飾設定を変えた場合、次の差分ビルドから変更を反映します。以前はクリーンビルドが必要でした。

### 保存とコレクション

- `[KSerializeField]` で Unity が標準では保存しない `Dictionary`、`HashSet`、タプル、null 許容型とその入れ子を、型を変えずに保存できます。`KSerializedMonoBehaviour` / `KSerializedScriptableObject` を継承するか、`KSerialization.Save` / `Load` を呼び出します。ほかのパッケージは不要です。`[NonSerialized]` と併用する想定で、インスペクターの編集は Undo に対応します。
- 値に変更がなければ再シリアライズしません。破損データは読み取れる範囲だけを読み、値が実際に変わるまで上書きしません。`[ShowSerializedData]` で保存内容を確認できます。
- MonoBehaviour、ScriptableObject、`[Serializable]` のクラスに `partial` を付けると、基底クラスを変えずにソースジェネレーターが保存処理を追加します。Unity オブジェクトに追加できない場合はコンパイルエラー（KI0001、KI0002、KI0004）が出ます。保存されない `[KSerializeField]` フィールドはインスペクターで示します。`[KSerializeField]` フィールド内の値はそのフィールドを持つ側で 1 回だけ保存します。
- *Project Settings > BoiledInspector > Compile-Time Checks* は既定でオフです。Unity が直接シリアライズするフィールドに `[Serializable]` のクラスや構造体が値として含まれ、その中の `[KSerializeField]` フィールドが Unity でも保存処理でも保存されないと断定できる場合に限り、コンパイルエラー KI0005 で原因に応じた対処を示します。アナライザーは独立した DLL で、オンの間だけエディタのコンパイル時に動作します（`BOILEDINSPECTOR_COMPILE_CHECKS`）。asmdef に `BoiledInspector.CompileChecks` の参照を追加してください。Unity が保存するフィールドはインスペクターの未保存警告から除外しました。
- リフレクションで取得する値（`[ShowInInspector]`、`[KSerializeField]`）はタプルを 1 行で表示し、null 許容型にはスイッチを付けます。リスト、配列、辞書、集合では要素を追加・削除できます。`ShowInInspector` はシリアライズしないオブジェクト、リスト、辞書、`ISet<T>` にも対応します。
- `SerializableTuple<T1, T2>` と `SerializableTuple<T1, T2, T3>` は各要素が 1 つの欄に収まれば 1 行に並べ、それ以外はラベル付きの行に分けます。C# タプルと相互に変換できます。
- `SerializableDictionary<TKey, TValue>` は表で編集できます。`DictionaryDrawerSettings` を追加しました。`SerializableHashSet<T>` は重複を警告し、`SerializableNullable<T>` はスイッチと値を 1 行に表示します。
- `ListDrawerSettings` に件数の入力欄、交互の背景色（行全体、ラベル列のみ、なし）、枠線、行選択（なし、単一、複数、Shift と Ctrl に対応）、選択と決定のコールバックを追加しました。ドラッグ中にはほかの行が移動して挿入先を示します。
- `OnCollectionChanged` は `CollectionChangeInfo` を受け取れます。変更の種類（追加、削除、移動、値の変更）、インデックス、変更前後の値が分かります。
- 行の削除、リストの縮小、追加の取り消しの際、簡易表示が行の再構築前に削除済みの要素を読んで `ObjectDisposedException` が出る問題を修正しました。
- 行のドラッグ時に、入れ子のリストの行までドロップ先に含める問題を修正しました。
- 表の行はドラッグで並べ替えられます。`TableList(HideToolbar = true)` でツールバーを隠せます。列見出しの端をドラッグして幅を変更し、ダブルクリックで初期値に戻せます。列幅はユーザーごとに保存します。
- `[TableMatrix]` で 2 次元配列とジャグ配列を表として編集できます。IMGUI による独自の `DrawElementMethod` も使えます。

### その他の属性とサンプル

- `[DrawWithUnity]` を付けるとメンバーまたは型全体を Unity 標準のインスペクターで描画し、BoiledInspector の表示用属性を無視します。独自に作成した要素にも Unity のプロパティメニューとプレハブのオーバーライド表示を追加しました。
- `[PreviewField(Below = true)]` はプレビューを欄の下に表示します。`ObjectFieldAlignment.Center` で `Right` と同じ右寄せになっていた問題を修正し、中央に配置するようにしました。
- プレハブの条件に加え、`EnableGUI`、`ChildGameObjectsOnly`、`RequiredListLength`、`DelayedProperty`、`Wrap`、`OnInspectorInit`、`OnInspectorDispose`、`OnStateUpdate`、`CustomContextMenu`、`Searchable`、`EnumPaging`、`ColorPalette`、`AssetList`、`AssetSelector`、`CustomValueDrawer`、`ResponsiveButtonGroup`、`ValueDropdown(AppendNextDrawer = true)` に対応しました。
- グループ：`HorizontalGroup`、`VerticalGroup`、`BoxGroup`、`FoldoutGroup`、`TitleGroup`、`TabGroup`、`ToggleGroup`、`ButtonGroup`、`ShowIfGroup`、`HideIfGroup`。`HorizontalGroup` の列幅が幅を指定していない入れ子の列にも適用される問題を修正しました。
- 属性の文字列で `@` から始まる式をデリゲートにコンパイルします。クラスに `[Searchable]` を付けると、入力に合わせてインスペクター全体を絞り込めます。
- `[Unit]` と `Units` 列挙型で基準単位と表示単位を変換し、バッジで表示単位を切り替えられます。`float` の単位変換後に 45 が 44.999999 と表示される問題を修正しました。
- `DrawMode = AttributedTypesOnly` のとき、属性のない MonoBehaviour と ScriptableObject にも `UseStandardTextGenerator` を適用するよう修正しました。Unity 6.3 の Advanced Text Generator でフォントアトラスが埋まると日本語、中国語、韓国語の文字が表示されなくなる問題を防ぎます。
- `[HorizontalLine]`、`[Blockquote]`、`[TypeInfoBox]`、`[ShowDrawerChain]`、`[HideReferenceObjectPicker]`、`[DisableContextMenu]`、`[HideInInlineEditors]`、`[ShowInInlineEditors]`、`[Tag]`、`[Layer]`、`[Scene]` を追加しました。
- `Samples~/Showcase` にショーケースのアセットと `KMenuEditorWindow` の例を収録しました。属性の例をウィンドウとアセットで確認できる 12 ページにまとめ、プレハブの条件を試すためのプレハブを用意しました。
- ソースから生成した属性一覧は `docs/attributes.ja.md` にあります。

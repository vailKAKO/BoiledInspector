# ベンチマーク

[English](benchmark.md)

## 設定画面の比較

2026 年 12 月 16 日に、Apple M2 Max、macOS 27.2.1、Unity 6000.3.11f1、Metal で計測しました。表示領域は 620 × 900 です。BoiledInspector 0.1 の開発版を使いました。

設定画面の 240 項目すべてを表示しました。うち 60 項目は条件付きで、すべて表示条件を満たすように設定しました。BoiledInspector と OSS では項目名を数え、有料アセットでは 60 個の表示条件を 1 つずつ切り替え、各項目の高さにあたる 20 px ずつ表示領域が変わることを確かめました。画面全体の高さにはわずかな差があり、ピクセル単位で同じ表示ではありません。

Unity を 100 回独立に起動し、各回で設定画面をもう一つの計測用画面と組にして、3 種類のインスペクターを計測しました。画面の順序 2 通りと、インスペクターの順序 6 通りを組み合わせ、それぞれ 8 回、計 96 回測りました。さらに事前に決めた 4 通りを各 1 回追加しました。設定画面を先に測った回と後に測った回は 50 回ずつです。以下の表とグラフには、240 項目すべてを表示した画面の値だけを載せています。棒は中央値です。括弧内と横線は測定値の P10〜P90（小さい順に並べた値の 10% 点から 90% 点、隣接する値を線形補間）で、信頼区間ではありません。単位はミリ秒です。

46 回目は計測前の初期化で Unity が応答しなくなり、同じ設定と順序で起動し直しました。値の取れた計測は除外せず、完了した 100 回を集計しました。最初の描画には、インスペクターの測定順が先・中・後の値が混ざっています。

<div class="benchmark-table" role="region" aria-label="計測結果" tabindex="0" markdown="block">

<!-- timings -->

| 対象 | 描画方法 | ウォームアップ後に開く (ms) | 再描画 1 回 (ms) | 先に測った組の最初の描画 (ms) | 後に測った組の最初の描画 (ms) | 残りの構築 (ms) | 表示条件の再評価 (ms) |
| --- | --- | ---: | ---: | ---: | ---: | ---: | ---: |
| 240 項目すべてを表示 | BoiledInspector | 20.28 (19.67–21.17) | 0.39 (0.36–0.42) | 105.34 (77.19–300.71) | 21.79 (20.63–22.71) | 33.79 (31.52–37.09) | 0.04745 (0.04539–0.04932) |
| 240 項目すべてを表示 | 有料アセット | 42.90 (40.84–46.29) | 7.70 (7.34–8.07) | 242.02 (232.65–447.60) | 44.77 (42.70–48.25) | 対象外 | 対象外 |
| 240 項目すべてを表示 | OSS | 139.02 (134.30–145.43) | 1.28 (1.20–1.34) | 230.41 (180.37–438.03) | 148.53 (140.28–154.87) | 対象外 | 対象外 |

<!-- /timings -->

</div>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/benchmark-first-show-ja-dark.svg">
  <img src="images/benchmark-first-show-ja-light.svg" alt="ウォームアップ後に開く（ms）。各方式の中央値は表に記載。" width="560">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/benchmark-repaint-ja-dark.svg">
  <img src="images/benchmark-repaint-ja-light.svg" alt="再描画 1 回（ms）。各方式の中央値は表に記載。" width="560">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/benchmark-first-open-ja-dark.svg">
  <img src="images/benchmark-first-open-ja-light.svg" alt="先に測った組の最初の描画（ms）。各方式の中央値は表に記載。" width="560">
</picture>

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="images/benchmark-second-open-ja-dark.svg">
  <img src="images/benchmark-second-open-ja-light.svg" alt="後に測った組の最初の描画（ms）。各方式の中央値は表に記載。" width="560">
</picture>

- ウォームアップ後に開く：最初の 2 回を除き、9 回開いたときの中央値を使います。
- 再描画 1 回：表示を変えずに 30 回再描画した後、続く 300 回の平均を使います。
- 最初の描画：起動後に各画面と描画方法の組み合わせを初めて試した値です。先に測った条件と後に測った条件を 50 回ずつに分けています。Unity の起動時間やスクリプトの再読み込み時間ではありません。
- 残りの構築：BoiledInspector は表示範囲を先に作ります。画面外の項目をまとめて作る時間は表示時間に含めていません。
- 表示条件の再評価：BoiledInspector が定期的に行う処理です。再描画に含めず、20 回試した後の 500 回の平均を使います。

表示時間はバッチモードの Unity でインスペクターを作り始めてから、計測用ウィンドウの同期描画が終わるまでです。ディスプレイに映るまでの時間や入力の遅延、FPS は測っていません。

折りたたみは初期状態が異なり、表と入れ子のリストも同じ構成にできなかったため、今回の比較から外しました。


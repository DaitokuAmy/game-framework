---
name: sample-game-ui
description: SampleGame の OutGame や常駐 UI で、画面・ダイアログ・UI Prefab の追加や修正、フォーカス、ViewModel の Bind、Navigator による画面遷移を扱うときに使う。
---

# SampleGame の画面と遷移

[画面の実装手順](../../../docs/develop/design/features/sample-game/dev-design-sample-game-out-game.md) から対象に近い画面を選び、Prefab と UIScreen、Presenter、遷移元をたどる。見た目だけの変更なら [UI デザイン](../../../docs/art/direction/rules/sample-game/art-direction-sample-game-ui-design-guidelines.md) と [UI アセット](../../../docs/art/direction/features/sample-game/art-direction-sample-game-ui-assets.md) を参照して既存の Bind と操作を維持する。

## 操作と状態をつなぐ

1. 一覧ならフォーカス中の候補、確定済みの選択、遷移先に渡す ID を区別する。画面を閉じて戻ったときに何を復元するかを決める。
2. UIScreen で表示を Bind し、操作を `…Event` で公開する。View は Core を含む他の `SampleGame.*` に依存しない。画面で使う値は読み取り用の契約で受け取り、兵科のようなゲーム側の型との変換は Presenter に置く。
3. Presenter の有効期間に購読して UseCase に渡す。入力アセットからの Back は InputSource → Gateway から同じ操作を呼ぶ。UseCase は遷移可否、ドメインの更新、ViewModelPort への反映、Navigator の呼び出しをまとめる。
4. 状態を共有する場合は、書き込み用 Port と View の読み取り用契約が同じ ViewModel を参照するよう登録する。[ミッション選択の実例](../../../docs/develop/design/features/sample-game/examples/dev-design-sample-game-mission-selection.md) で非同期のプレビューと行の購読の寿命を確認する。

## 遷移経路と見た目を確認する

- 新規画面は Presenter の `ScreenAssetId`、Prefab のシリアライズ参照、ScreenNode の型引数、ノード ID、Bootstrap の親子関係、IAppNavigator と実装を照合する。確認ダイアログは既存の DialogNavigator の呼び出しと取り消し方をたどる。
- 一覧を作り直す前に古い行の購読を解除する。候補を連続で変えて、遅れて届いた画像が現在の表示を上書きしないか調べる。
- 該当する入力機器で開く → 選択 → 戻る → 再表示を試す。フォーカスの復元、戻る操作一回につき一段の遷移、ダイアログ中のキャンセルを確認する。レイアウト変更時は Game View で文字切れ、選択表示、異なる縦横比を確認する。

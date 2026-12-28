---
name: sample-game-battle
description: SampleGame の Battle で入力、カメラ操作、接触センサーやゲームルールを UseCase とドメインにつなぐときに使う。出撃後の進行や Tick 順、複数の対象が関わる行動も扱う。
---

# SampleGame のバトル進行

[Battle の進行と更新順](../../../docs/develop/design/features/sample-game/dev-design-sample-game-battle.md) で、操作が有効になる時点と停止する時点を確認する。入力が届くこと、ゲーム上で操作が成立すること、View に表示されることを各段階で検証できるようにする。

## 入口を選ぶ

- 操作入力は対象の InputAction アセット、シーンの InputSource、Gateway の接続を追う。継続値は入力終了時のゼロと無効化時のリセットまで扱う。押下は同じ操作が複数回発火しないことを確認する。
- 接触は Query が対象や形状を受け、Gateway がセンサーを登録・更新する。初回、継続、開始、終了のどれを UseCase へ渡すかはゲームの条件から選ぶ。検出中でも上昇から下降へ変われば判断が変わる例は [接地とジャンプ](../../../docs/develop/design/features/sample-game/examples/dev-design-sample-game-player-jump.md) を読む。
- シーンの InputSource は Installer、Gateway は SessionNode に登録する。購読や Tick の解除は登録した側に対応させる。セッションの開始・終了は SessionUseCase、プレイ中の個別操作は PlayerUseCase や CameraUseCase などへ渡す。

## 判定と反映をつなぐ

1. 画面上の観測値とモデルが持つ状態を区別し、UseCase から DomainService に操作を依頼する。ジャンプなら初速を与える時点でモデル側の接地も解除されるか確認する。
2. 確定した結果から、再 Bind 時も必要な値を ViewModelPort、特定の View への操作を ViewPort に渡す。投げ技など複数対象に及ぶ場合は、判定に使う両者と操作する Actor を特定し、同時に始める指示と完了を待つ範囲を UseCase で決める。[行動と再生の分担](../../../docs/develop/design/features/game-framework/dev-design-game-framework-actor-actions.md) を参照する。
3. 更新が必要なら、入力、View、Body、観測、Camera のどの時点の値を読むかを `UpdateOrder`、`LateUpdateOrder` と実際の登録箇所で照合する。移動結果の補正とドメインの接地判定を独立させる。

成立と不成立を各一例で追い、不成立時の消費や再生の有無、長押し・入力解除、退出直後に残る入力や観測を確認する。センサーの初回観測を接触開始として扱っていないかも確認する。

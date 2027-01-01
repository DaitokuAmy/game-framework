---
name: sample-game-actor
description: SampleGame と SampleGameEngine で Actor を追加・差し替えする、Coordinator や ViewPort を実装する、ActorBody、ActorView、ActorActionPlayer の基礎状態・アクション・割り込みを組むときに使う。
---

# SampleGame の Actor とアクション

[Actor の組み立てと表示](../../../docs/develop/design/features/sample-game/dev-design-sample-game-actors.md) を読む。似た対象を Stage・Player・Camera から選び、既存の Actor に足す操作か、新たに寿命を持つ実体かを判断する。再生だけの変更なら既存の生成経路を使う。

## 生成から解放まで

- 対象を選ぶ ID、Prefab またはシーン、表示設定、配置時の Pose や追従先を確認する。[素材とロードの分担](../../../docs/develop/design/features/sample-game/dev-design-sample-game-assets.md) に沿って Repository から取得する。
- Lifecycle の Coordinator が専用の ActorManager を持ち、生成、Port 取得、更新登録、削除をまとめる。複数体は Manager の ID 検索を使う。別の辞書や一体分のフィールドを重ねない。
- Body を View より先に設定し、View の Attach で参照を取得する。Detach で参照と購読を解除する。Body を別 Actor に引き継ぐ場合は、解放する所有者と更新する Manager が重複しないことを確かめる。
- 必要な Presenter、View、Body の Tick と LateTick をセッションの更新順に合わせる。ViewModel に周期処理を追加する前に Bind で済むかを検討する。Body の有効状態、描画の可視性、Actor 全体の有効状態は個別に選ぶ。

## 操作と再生

- 生成後の操作は Coordinator から Port を取得して行う。表示状態は ViewModelPort、再生・座標取得・完了待ちは ViewPort に置く。Presenter が View を操作し、View は ViewModel を Bind する。[ジャンプの実例](../../../docs/develop/design/features/sample-game/examples/dev-design-sample-game-player-jump.md) で両経路を照合する。
- [基礎状態とアクション](../../../docs/develop/design/features/game-framework/dev-design-game-framework-actor-actions.md) を参照し、終了後の戻り先と、別の再生で割り込まれる動作を分ける。溜め中のループも割り込み対象になる。溜め量、コンボ、投げの成立はゲーム側が決める。独立して割り込める部位には別の Player を検討する。
- State は `Enter`、`Tick`、`Exit` で開始、進行、後始末を表す。View のネスト型にする場合は State ごとに partial ファイルを分ける。`ActionHandle` を待つ側は終了理由を確認し、古い処理が新しい再生を止めないようにする。

変更に応じて、再生中の Base 変更、Action A から B への直接の差し替え、途中の破棄、再 Bind、同種の二体のうち一体だけの削除を試す。

# バトル（中継線防衛）

兵科、任務、難易度を確定して出撃する。中継機のそばに降下し、三波の飛行機械を迎撃する。

## バトルの進行

```mermaid
flowchart TD
    A[出撃準備で兵科・任務・難易度を確定] --> B[出撃・戦闘開始]
    B --> C[敵のウェーブを迎撃]
    C -->|次の波がある| D[装填・装甲と中継機を回復]
    D --> C
    C -->|最終波を撃破| E[勝利]
    C -->|装甲または中継機耐久がゼロ| F[敗北]
    E --> G[戦果表示]
    F --> G
    G -->|帰還| H[出撃準備]
    C -->|途中撤退・戦績に記録しない| H
```

## 勝敗・補給・得点

- 最終波の指揮機を含む全機を撃破すると勝利。プレイヤーの装甲か中継機の耐久がゼロになると敗北。
- 各波の全機がいなくなると装填し、装甲 25、中継機耐久 12 をそれぞれ上限まで回復する。
- 得点は [敵機ごとの撃破点](../../../specification/features/sample-game/planning-specification-sample-game-battle-settings.md#敵機と編成) を合計する。勝利した場合は、残り装甲と中継機耐久の合計の 5 倍を加算する。最後に難易度順で 1～5 倍の補正をかける。
- 戦闘中に Esc / B を押すとポーズを開く。「戦闘再開」または Esc / B で再開し、撤退を選んで確認すると出撃準備に戻る。決着前の撤退は戦績に含めない。
- 決着後にカメラ演出と戦果表示が始まる。演出中でも Esc / B で出撃準備へ戻れる。出撃メニューで戦績と操作方法を確認し、装備や難易度を変えて再挑戦できる。

## 個別仕様

- [バトルの設定仕様](../../../specification/features/sample-game/planning-specification-sample-game-battle-settings.md) — データ・アセットの設定先と設定項目
- [プレイヤー](planning-game-design-sample-game-battle-player.md) — 入力、操作の成立条件、兵科と装備
- [敵機](planning-game-design-sample-game-battle-enemy.md) — 共通ルール、機種ごとの行動と対処
- [ステージ](planning-game-design-sample-game-battle-stage.md) — 任務ごとの地形、射線、中継機の位置

[防衛戦の実装設計](../../../../develop/design/features/sample-game/dev-design-sample-game-signal-break.md) · [防衛戦のレビューと検証](../../../../develop/testing/features/sample-game/dev-testing-sample-game-signal-break.md)

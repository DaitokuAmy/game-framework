# PBI-0002 兵科ごとに武器を変更する

- 優先順位：2
- 状態：未着手
- ユーザーストーリー：プレイヤーとして、出撃前に選んだ兵科が扱える武器から装備を選び、戦い方を変えたい。
- 依存先：[PBI-0001 兵科を切り替えて出撃する](../pbi-0001-class-selection/README.md)

## 受け入れ条件

- アウトゲームの兵科編集画面で、選んだ兵科が装備できる所持武器を確認し、装備を変更できる。
- 対象兵科が扱えない武器は装備できない。
- 装備を変更して出撃すると、選んだ武器で戦闘を開始する。
- 戦闘中の武器の見た目は、装備した武器に応じて切り替わる。

関連資料は [出撃準備の画面遷移](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-ui-flow.md) と [戦闘設定](../../../docs/planning/specification/features/sample-game/planning-specification-sample-game-battle-settings.md)。

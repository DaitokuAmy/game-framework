# サブエージェント定義のひな形

[agent.toml](agent.toml) を基に、役割、許可する操作、禁止する操作、成果物を記入する。作業手順、チェックリストの選び方、具体的な参照資料はスキルに記載する。採用する定義は `.codex/agents/` に置く。ファイル名は `{domain}-{role}.toml` とし、`name` にも同じ役割が分かる名前を付ける。

| 領域 | 役割の例 | 成果物 |
|---|---|---|
| planning | planner | 機能仕様書、未決定事項 |
| develop | designer | 設計書、依存関係と失敗条件 |
| develop | programmer | 実装、検証結果 |
| develop | tester | テスト、実行結果 |
| develop | reviewer | 指摘と根拠、確認結果 |
| art | modeler | 制作データ、品質条件の確認結果 |
| common | researcher | 調査結果と根拠 |

ひな形の権限は読み取り専用。成果物の作成や編集を担当させる場合は、必要な権限を定義に記載する。モデルと推論強度は担当作業に応じて決める。

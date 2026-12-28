# 開発ワークフロー

- [機能開発](feature-development.yaml) — PBI の着手判断から、仕様・設計・実装のレビュー、QA、受け入れ、振り返りまでをつなぐ定義案。

## PBI を起点に進める

1. [プロダクトバックログ](../../backlog/README.md) から対象の PBI を選び、PBI のパス、対象名、機能名を指定する。着手時に依存先、目的、守るべき条件を確認する。
2. `start` から順に進み、工程の判定に対応する `next` を選ぶ。PBI には現在の工程、判定、差し戻し理由、合意した判断、成果物へのリンクを記録する。個別の作業は `pbi.json` のトップレベルの `tasks` を参照し、タスク ID で特定する。
3. 作成担当とは別の担当が仕様・クラス設計・実装をレビューする。画面やユーザー操作を変更する場合は、仕様レビュー後に UI 設計とワイヤーフレームレビューも通す。差し戻し後は原因の工程へ戻り、修正した成果物で該当するレビューをやり直す。
4. QA とプロダクトオーナーの受け入れが通れば PBI を完了にする。必須確認ができない場合や修正上限を超える場合は、未解決事項と再開工程を記録して保留する。どちらの場合も振り返り担当が改善案を返し、PBI の `retrospective.md` にまとめる。

## 成果物の置き場所

| 成果物 | 格納先 |
| --- | --- |
| ゲームデザイン | `docs/planning/game-design/features/{target}/` |
| 機能仕様書、画面設計、ワイヤーフレーム | `docs/planning/specification/features/{target}/` |
| クラス設計書 | `docs/develop/design/features/{target}/` |
| 実装・テストコード | 対象となる Unity プロジェクトまたはパッケージ内の既存配置 |
| 進捗、判断、振り返り | バックログの対象 PBI フォルダ |

YAML の `template` と `output_path` はリポジトリルートからのパス。`{target}` には `sample-game` など、`{feature}` には `mission-selection` などを指定する。対応する正式資料がすでにある場合や差し戻し時は、同じ文書を更新して PBI から参照する。

修正は差し戻し先の工程ごとに `max_revisions` 回まで行う。現在は各工程2回。例えば仕様と画面設計を1回ずつ修正した後でも、クラス設計は2回修正できる。レビューや QA など複数の工程から同じ工程に差し戻す場合は合算する。初回作業と中断した作業の再開は数えない。同じ工程への3回目の差し戻しで保留にし、工程別の回数と停止理由を PBI に記録する。

## Python で実行する

Python 3.11 以上、PyYAML、利用可能な Codex CLI が必要。リポジトリルートから、登録済みの PBI フォルダを指定する。以下の PBI パスは例。

```powershell
python -m pip install -r workflows/requirements.txt
python workflows/run_workflow.py backlog/sample-game/pbi-0001-mission-preview --dry-run
python workflows/run_workflow.py backlog/sample-game/pbi-0001-mission-preview
```

- `--dry-run` は YAML、担当、スキル、分岐を検査して表示する。Codex の呼び出しやファイルの更新は行わない。
- 通常実行では、工程ごとに独立した `codex exec` セッションを起動する。指定した Agent の指示と権限、適用する Skill、PBI、前工程の結果を渡し、構造化結果から次工程を選ぶ。これは Codex 内部でサブエージェントを起動する方式とは別。
- 成果物は指定した正式フォルダに置く。PBI の `README.md` には実行結果の区画を追記し、完了・保留後の振り返りは `retrospective.md` に保存する。
- `--resume` は CLI エラーや中断後に、最後に保存した工程から続ける。中断した工程がファイルを変更済みの場合は、その差分を確認してから再開する。旧形式の累計回数は履歴から工程別に集計し直す。旧上限による保留で差し戻し先に修正枠が残っていれば、その工程から再開する。それ以外の保留と完了では未保存の振り返りだけを再開できる。
- `--feature` で成果物の機能名を指定できる。既定値は PBI フォルダ名の主題部分。終了コードは完了が `0`、保留が `1`、実行エラーが `2`。

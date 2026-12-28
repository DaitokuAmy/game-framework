---
name: develop-run-workflow
description: 登録済みの PBI を対象に、リポジトリの機能開発ワークフローを実行・再開し、工程の進捗と結果を確認する。「PBI-0001 の開発を回して」「開発ワークフローを再開して」などの依頼に使う。
---

# PBI の開発ワークフローを実行する

[実行手順](../../../workflows/develop/README.md) と [実行スクリプト](../../../workflows/run_workflow.py) を使う。以下のコマンドはリポジトリルートで実行する。

## 対象を決める

1. 依頼と直前の会話から対象と ID を特定し、`backlog/{target}/pbi-{id}-{subject}/` を探す。ID は対象ごとに発行される。候補が複数残る場合だけ対象を確認する。
2. 対象の `README.md`、`pbi.json`、キックオフ議事録を参照し、合意した範囲、依存先、タスク、未決事項を確認する。キックオフ中なら開発開始に必要な判断を先に解決する。
3. 既存の差分と対象フォルダの `.workflow-state.json` を確認する。進捗確認だけの依頼では保存済みの工程と履歴を報告する。

## 実行と再開

PowerShell で特定した相対パスを `$pbi` に設定する。以下は SampleGame の例。

```powershell
$pbi = 'backlog/sample-game/pbi-0001-class-selection'
python -X utf8 workflows/run_workflow.py $pbi --dry-run
```

`--dry-run` は工程定義を検査する。Windows のデスクトップ版から起動するときは、子 CLI が対象ファイルを読めることも実行前に確認する。

```powershell
$index = Join-Path $pbi 'README.md'
codex sandbox -c 'sandbox_mode="read-only"' -- powershell.exe -NoProfile -Command "Test-Path -LiteralPath '$index' -PathType Leaf"
```

`app runtime provisioning service is unavailable` が出た場合は、独立した Codex CLI の実行環境で再確認する。単体版の `codex.exe` を含むディレクトリを実行プロセスの PATH の先頭に置き、デスクトップ版固有の `CODEX_WINDOWS_REGISTERED_CORE` と `CODEX_WINDOWS_SANDBOX_PACKAGE_FAMILY` は単体版に引き継がない。各工程のサンドボックス設定は担当 Agent の定義に従う。読み取り確認と本実行は同じ環境で行う。

検査に成功したら、実行依頼に対しては保存状態に応じて次のいずれかを行う。

- 初回は `python -X utf8 workflows/run_workflow.py $pbi` を実行する。長い実装を含む場合は、工程ごとの制限時間を `--timeout 3600` などで秒単位で指定できる。
- 中断時は直前の工程による差分と実行中のプロセスを確認し、同じ定義・機能名で `--resume` を付けて続ける。初回に `--feature` を指定した場合は同じ値を渡す。
- 実行中なら既存の実行を追う。ロックファイルは終了後も残るため、ファイルの有無だけで実行中と判断しない。
- 修正上限は差し戻し先ごとに適用する。旧形式の累計上限で保留になった場合は、再開依頼時に `--resume` で工程別に再集計し、修正枠が残っている差し戻し先から続ける。それ以外の保留と完了では未保存の振り返りだけを再開できる。

## 進捗と結果

各工程で独立した Codex CLI が起動する。待機中は標準出力と PBI の `README.md` にある「ワークフロー実行」を追う。工程の進捗と個別タスクの状態は別に扱う。

終了コードが 0 なら受け入れ結果と成果物、1 なら保留の根拠と必要な判断・再開候補を確認し、振り返りと合わせて報告する。2 または中断時は原因を調べ、復旧できたら保存状態に応じて続ける。

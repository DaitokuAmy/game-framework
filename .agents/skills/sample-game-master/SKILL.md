---
name: sample-game-master
description: SampleGame のマスターデータの行やテーブルを追加・変更する、ID とリレーションを設計する、TableData と MasterRepository を実装・検証するときに使う。
---

# SampleGame のマスターデータ

[マスター共通ルールと個別定義](../../../docs/develop/design/rules/sample-game/dev-design-sample-game-master-data.md) から対象テーブルの項目、ID、参照先、制作元を確認する。既存行の変更なら参照元と影響する表示・操作に絞る。スキーマ変更時は保存形式、利用契約、定義文書を一緒に確認する。

## データと利用者を決める

1. 固定の定義、実行中に変わるモデルの値、見た目の設定を分ける。一行の意味と一意性を決め、単一取得とグループ取得に対応するテーブルを選ぶ。
2. 主キー、参照 ID、素材キー、実行中の個体 ID を区別する。例えば Mission から Stage へは `BattleStageId`、Stage からシーンへは `AssetKey` を使う。予約項目の用途や ID の桁を他テーブルから推測しない。
3. [クラス配置](../../../docs/develop/architecture/rules/sample-game/dev-architecture-sample-game-class-placement.md) に沿って Core に読み取り契約、Infrastructure に TableData と Record、利用するセッションの Application に Repository 契約を置く。参照先の解決が必要なら Repository でまとめる。View へは表示に使う値を渡す。
4. セッションのロードから DomainService での初期化、表示への反映、Storage の解放までをたどる。セッションをまたぐ選択は確定した ID を渡し、遷移先で定義を取得する。

## 確認すること

- 指定された制作元から Unity が読む `.asset` に反映されているか。必須値、重複、参照切れ、先頭ゼロ、一覧の順序をテーブルの仕様に沿って確認する。
- [素材キーの解決先](../../../docs/develop/design/features/sample-game/dev-design-sample-game-assets.md) を Request と照合する。複数行から一つの素材を共有する場合は、参照元すべてへの影響を確認する。
- 新規テーブルなら共通ルールの一覧から個別定義へリンクする。項目を変えたら個別定義と既存データの移行要否を確認する。

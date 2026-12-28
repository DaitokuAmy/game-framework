# BattleMission（出撃ミッション）

[テーブル](../../../../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_mission_table.gftable) · [読み取り契約](../../../../../../Assets/SampleGame/Scripts/Runtime/Common/Core/IBattleMissionMaster.cs)

| 項目 | 型 | 内容 |
| --- | --- | --- |
| Id | string | ミッションを識別する固定 ID。例は `mission_001` |
| Name | string | 一覧と詳細に表示するミッション名 |
| Description | string | 詳細欄に表示する作戦説明。空欄可 |
| ThumbnailAssetKey | string | サムネイルを指定する ASCII 数字4桁のキー。空欄可 |
| BattleStageId | string | 出撃先の [BattleStage ID](dev-design-sample-game-master-data-battle-stage.md) |
| StrikerBattleEnemyId | string | 突撃機の [BattleEnemy ID](dev-design-sample-game-master-data-battle-enemy.md)。初期値は `0001` |
| SniperBattleEnemyId | string | 狙撃機の BattleEnemy ID。初期値は `0002` |
| CommanderBattleEnemyId | string | 指揮機の BattleEnemy ID。初期値は `0003` |
| InitialCount | int | 最初の波に出現する機数。1 以上 |
| SniperInterval | int | 狙撃機を混ぜる機数間隔。2 以上 |
| ApproachHeight | float | 進入時の追加高度。0 以上 |

1 行は全難易度で共通する 1 ミッション。Id はテーブル内で一意とし、Name は空白のみにできない。Description と ThumbnailAssetKey 以外は必須。一覧は格納順で表示する。サムネイルは複数行で共有でき、キーが空欄か読み込みに失敗した場合は共通プレビューを使う。

| Id | Name | ThumbnailAssetKey | BattleStageId | InitialCount | SniperInterval | ApproachHeight |
| --- | --- | --- | --- | --- | --- | --- |
| mission_001 | 初動迎撃 | 0001 | stage_001 | 8 | 5 | 0 |
| mission_002 | 包囲を破れ | 0002 | stage_002 | 12 | 5 | 4 |
| mission_003 | 紫電の雨 | 0003 | stage_003 | 15 | 3 | 2 |
| mission_004 | 最後の通信 | 0004 | stage_003 | 20 | 5 | 1 |

確定した Id を出撃先へ渡し、Battle で Stage と敵機の定義を解決する。画面の取得・確定処理は [ミッション選択の実装](../dev-design-sample-game-out-game.md)、敵機の出現は [バトルの進行](../dev-design-sample-game-battle.md) を参照する。

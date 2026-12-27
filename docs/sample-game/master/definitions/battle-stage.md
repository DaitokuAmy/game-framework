# BattleStage マスター定義

ミッションの `BattleStageId` から、バトル開始時に表示する Stage Actor を解決する。

[マスターデータ定義ルール](../README.md) に従う。

| プロパティ | 型 | 制約・用途 |
| --- | --- | --- |
| `Id` | `string` | 必須。テーブル内で一意。ミッションの `BattleStageId` が参照する |
| `AssetKey` | `string` | 必須。`StageActorCoordinator.CreateAsync` に渡す Stage Actor のアセットキー。例は `0001` |
| `DataKey` | `string` | 任意。将来使用する予約列。空欄可 |

テーブル型は `SampleGame.Infrastructure.BattleStageTableData`。テーブルアセットは [dat_gameplay_battle_stage_table.asset](../../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_stage_table.asset) に配置する。Battle Session の `IMasterRepository` がミッションテーブルとともにロードし、`SessionUseCase` が確定したミッション ID からステージのアセットキーを解決する。

Stage Actor のシーンは `Assets/SampleGameAssets/Actor/Stage/<AssetKey>/Scenes/` に配置する。床や遮蔽物は Field の Prefab に含める。ステージ内の Locator はシーン側に置く。防衛戦に必要なキーと編集方法は [SIGNAL BREAK](../../signal-break.md#ステージの編集) を参照する。[Field と Stage の組み立て](../../assets.md) を参照する。

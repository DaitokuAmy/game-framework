# BattleStage（出撃先ステージ）

[テーブル](../../../../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_stage_table.gftable) · [読み取り契約](../../../../../../Assets/SampleGame/Scripts/Runtime/Common/Core/IBattleStageMaster.cs)

| 項目 | 型 | 内容 |
| --- | --- | --- |
| Id | string | ステージマスターの ID |
| AssetKey | string | Stage Actor のシーンを指定するアセットキー |
| DataKey | string | 将来使用する予約列。空欄可 |

Id と AssetKey は必須。Id はテーブル内で一意とし、[BattleMission](dev-design-sample-game-master-data-battle-mission.md) の BattleStageId が参照する。

| Id | AssetKey |
| --- | --- |
| stage_001 | 0001 |
| stage_002 | 0002 |
| stage_003 | 0003 |

AssetKey は `Assets/SampleGameAssets/Actor/Stage/<AssetKey>/Scenes/` のシーンに対応する。素材の構成は [Field と Stage の組み立て](../dev-design-sample-game-assets.md)、防衛戦の配置条件は [ステージの編集](../dev-design-sample-game-signal-break.md#ステージの編集) を参照する。

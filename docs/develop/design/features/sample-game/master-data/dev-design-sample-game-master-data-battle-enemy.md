# BattleEnemy（敵機）

[テーブル](../../../../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_enemy_table.gftable) · [読み取り契約](../../../../../../Assets/SampleGame/Scripts/Runtime/Common/Core/IBattleEnemyMaster.cs)

| 項目 | 型 | 内容 |
| --- | --- | --- |
| Id | string | 敵機マスターの ID |
| AssetKey | string | 敵機 Prefab のアセットキー |
| Health | int | 補正前の耐久値 |
| Score | int | 補正前の撃破点 |

全列必須。Id は一意な 4 桁の文字列。Health は正の値、Score は 0 以上。[任務](dev-design-sample-game-master-data-battle-mission.md) ごとに、突撃機・狙撃機・指揮機の定義を Id で指定する。行の順序は問わない。敵の行または Prefab がない場合は戦闘を開始しない。Prefab ルートの `SphereReceiveCollider` が被弾範囲を持つ。中心と半径は Prefab モードで機体を選択して調整する。

| Id | 初期の割り当て | AssetKey |
| --- | --- | --- |
| 0001 | 突撃機 | enm_0001_00 |
| 0002 | 狙撃機 | enm_0001_01 |
| 0003 | 指揮機 | enm_0001_02 |

[機種別 Prefab](../../../../../../Assets/SampleGameAssets/Actor/Enemy/0001/Prefabs) の 01・02 は 00 の Variant。装甲マテリアルを上書きする。被弾中は発光用マテリアルに切り替え、終了後に各インスタンスの元の装甲に戻す。

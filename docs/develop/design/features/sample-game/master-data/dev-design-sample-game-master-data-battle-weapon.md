# 武器種別ごとのマスター

[マシンガン](../../../../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_machine_gun_table.gftable) · [レーザー](../../../../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_laser_table.gftable) · [読み取り契約](../../../../../../Assets/SampleGame/Scripts/Runtime/Common/Core/IBattleWeaponMaster.cs)

各テーブルが武器ID、装備可能な兵科ID、名称、アセットキー、初期所持、射程、装填時間、性能項目ごとのレベル補正を持つ。IDは武器種別をまたいで一意な4桁の文字列とする。

| テーブル | 種別固有の項目 |
| --- | --- |
| BattleMachineGun | 装弾数、一発の威力、連射間隔 |
| BattleLaser | エネルギー容量、毎秒消費量、秒間ダメージ、命中間隔 |

レーザーは最大照射時間内に1回以上の整数ダメージが成立することを検査する。発射モデルはそれぞれのマスターインターフェースを受け取り、武器種別の性能を使って発射を処理する。

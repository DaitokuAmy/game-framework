# BattleWeapon（主武器）

[テーブル](../../../../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_weapon_table.gftable) · [読み取り契約](../../../../../../Assets/SampleGame/Scripts/Runtime/Common/Core/IBattleWeaponMaster.cs)

| 項目 | 型 | 内容 |
| --- | --- | --- |
| Id | string | 主武器マスターの ID |
| Name | string | 武器の表示名 |
| AssetKey | string | 武器 Prefab のアセットキー |
| DataKey | string | [BattleWeaponActorData](../../../../../../Assets/SampleGameAssets/Actor/Weapon/0001/Data/dat_act_wpn_0001_battle.asset) のキー。弾の Prefab、手元の補正と発射シーケンスを指定する |
| Magazine | int | 一弾倉の装弾数 |
| Power | int | 一発の威力 |
| Interval | float | 連射間隔（秒） |
| ReloadDuration | float | 装填に必要な秒数 |
| BlastRadius | float | 爆風の半径。直接攻撃では 0 |

全列必須。Id は一意な 4 桁の文字列。Magazine、Power、Interval、ReloadDuration は正の値、BlastRadius は 0 以上を指定する。爆風の有無はこの半径で決める。

[標準装備](dev-design-sample-game-master-data-battle-loadout.md) から Id を参照する。行の順序は自由。4 種の主武器は見た目を共有し、AssetKey に `wpn_0001_00`、DataKey に `0001` を指定している。見た目を分ける場合は [武器の Prefab](../../../../../../Assets/SampleGameAssets/Actor/Weapon/0001/Prefabs) を追加し、Addressables と AssetKey を更新する。未登録のキーでは戦闘を開始しない。

# BattleLoadout（兵科別の標準装備）

[テーブル](../../../../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_loadout_table.gftable) · [読み取り契約](../../../../../../Assets/SampleGame/Scripts/Runtime/Common/Core/IBattleLoadoutMaster.cs)

| 項目 | 型 | 内容 |
| --- | --- | --- |
| Id | string | 兵科別の標準装備マスターの ID |
| Role | SortieRole | 装備を使う兵科 |
| Armor | int | 装甲の上限 |
| BattleWeaponId | string | 主武器の BattleWeapon ID |

全列必須。各兵科に 1 行を対応させる。Id は一意な 4 桁の文字列、Role は重複不可、Armor は正の整数。[BattleWeapon](dev-design-sample-game-master-data-battle-weapon.md) に存在する ID を指定する。並び順は選択に影響しない。

出撃準備で Role から検索し、確認時の Id を SortiePlan.BattleLoadoutId に記録する。Battle で同じ行を ID から引き直す。兵科や武器の参照が欠けている場合は出撃処理を中止する。

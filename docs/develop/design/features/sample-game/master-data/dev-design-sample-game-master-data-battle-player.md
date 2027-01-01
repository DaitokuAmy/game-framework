# BattlePlayer（操作プレイヤー）

[テーブル](../../../../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_player_table.gftable) · [読み取り契約](../../../../../../Assets/SampleGame/Scripts/Runtime/Common/Core/IBattlePlayerMaster.cs)

| 項目 | 型 | 内容 |
| --- | --- | --- |
| Id | string | プレイヤーマスターの ID |
| AssetKey | string | Character Prefab のアセットキー。形式は `chr_<キャラクターID>_<バリエーション>` |
| DataKey | string | Character の ActorData のキー |

全列必須。Id はテーブル内で一意とし、行の順序は問わない。Prefab と ActorData の組み合わせは [表示用アセット](../dev-design-sample-game-assets.md) を参照する。

| Id | AssetKey | DataKey |
| --- | --- | --- |
| player_001 | chr_0001_00 | 0001 |

現在は [Battle の初期化](../dev-design-sample-game-battle.md) でプレイヤー 1 体を生成し、マスターの Id を Actor ID にも使う。未登録の ID、空のキー、参照先の欠落は生成前に確認する。

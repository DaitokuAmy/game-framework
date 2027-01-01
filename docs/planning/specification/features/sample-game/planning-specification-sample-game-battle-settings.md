# バトルの設定仕様

[バトルのゲームデザイン](../../../game-design/features/sample-game/planning-game-design-sample-game-battle.md)にあるルールを、どのデータやアセットで設定するかをまとめる。マスター項目の型、必須条件、参照 ID の詳細は、各マスター定義で確認する。

## プレイヤーと装備

| 設定する内容 | 設定先 | 項目 |
| --- | --- | --- |
| 操作キャラクターの見た目と表示用データ | [BattlePlayer](../../../../develop/design/features/sample-game/master-data/dev-design-sample-game-master-data-battle-player.md) | Prefab のキー、ActorData のキー |
| 兵科別の装甲と主武器 | [BattleLoadout](../../../../develop/design/features/sample-game/master-data/dev-design-sample-game-master-data-battle-loadout.md) | 兵科、装甲上限、主武器 ID |
| 武器の性能と素材 | [BattleWeapon](../../../../develop/design/features/sample-game/master-data/dev-design-sample-game-master-data-battle-weapon.md) | 装弾数、威力、連射間隔、装填時間、爆風半径、Prefab と ActorData のキー |
| 入力の割り当て | [Battle の Input Action Asset](../../../../../Assets/SampleGame/Gameplay/Input/dat_gameplay_input_action_battle.inputactions) | キーボード・マウスとゲームパッドのバインド |

| 兵科 | 主兵装 | 装甲 | 装弾数 | 威力 | 特徴 |
| --- | --- | --- | --- | --- | --- |
| 遊撃兵 | SABLE AR | 130 | 32 | 29 | 全距離向きの連射 |
| 高速射手 | ARC SMG | 85 | 60 | 14 | 短い連射間隔 |
| 爆撃兵 | NOVA GL | 110 | 8 | 74 | 命中地点の半径 4.5 m にも攻撃 |
| 重装兵 | RAIL GUN | 180 | 6 | 175 | 指揮機に有効な高威力の単発弾 |

## 敵機と編成

| 設定する内容 | 設定先 | 項目 |
| --- | --- | --- |
| 機種ごとの基礎耐久、撃破点、外観 | [BattleEnemy](../../../../develop/design/features/sample-game/master-data/dev-design-sample-game-master-data-battle-enemy.md) | Health、Score、敵機 Prefab のキー |
| 任務ごとの敵機と飛行高度 | [BattleMission](../../../../develop/design/features/sample-game/master-data/dev-design-sample-game-master-data-battle-mission.md) | 突撃機・狙撃機・指揮機の ID、初期出現機数、狙撃機を混ぜる間隔、進入時の追加高度 |
| 接近、旋回、予告、攻撃間隔 | [現行の行動実装](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Domain/EnemyModel.cs) | 攻撃対象、接近距離、予告時間、再攻撃までの時間は行動側で定義。テーブルで調整できる項目と区別する |

| 機種 | 基礎耐久 | 撃破点 |
| --- | --- | --- |
| 突撃機 | 38 | 100 |
| 狙撃機 | 72 | 200 |
| 指揮機 | 700 | 1500 |

## ステージの配置と広さ

| 設定する内容 | 設定先 | 項目 |
| --- | --- | --- |
| 任務からステージへの対応 | [BattleMission](../../../../develop/design/features/sample-game/master-data/dev-design-sample-game-master-data-battle-mission.md) → [BattleStage](../../../../develop/design/features/sample-game/master-data/dev-design-sample-game-master-data-battle-stage.md) | ステージ ID とシーンを解決するアセットキー |
| プレイヤーの出現地点 | Stage シーン | `player_spawn`。位置と向き |
| 中継機 | Stage シーン | `relay`。防衛対象の位置 |
| 敵機の進入口 | Stage シーン | `approach_front`、`approach_right`、`approach_left`。すべて必須 |
| 地面、遮蔽物、当たり判定 | Field Prefab | 足場、通路、壁、高台。接地と射線を確認する |

各ロケーターはオブジェクト名ではなくキーで指定する。配置手順は [ステージの編集](../../../../develop/design/features/sample-game/dev-design-sample-game-signal-break.md#ステージの編集) を参照する。

| 任務 | 既存地形の外形の目安 |
| --- | --- |
| 初動迎撃 | 約 360 m × 360 m |
| 包囲を破れ | 約 450 m × 450 m |
| 紫電の雨・最後の通信 | 約 500 m × 500 m |

外形は既存の Field Prefab の描画範囲を Unity で測った参考値。移動可能範囲の測定値ではない。戦闘エリアの設計時は、回避距離 4 m、パルス半径 16 m、最長射程 80 m を目安にする。端の境界と場外・落下時の扱いは未決定。

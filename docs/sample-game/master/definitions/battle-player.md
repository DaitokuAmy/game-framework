# BattlePlayer マスター定義

バトルで操作するプレイヤーの定義と、表示に使用する Character の Prefab・ActorData を対応付ける。[マスターデータ定義ルール](../README.md) に従う。

[BattlePlayerTableData](../../../../Assets/SampleGame/Scripts/Runtime/Common/Infrastructure/Table/BattlePlayerTableData.cs) は `ScriptableTableData<string, BattlePlayerTableData.Record>` を継承する。各行は `ITableRecord<string>` と [IBattlePlayerMaster](../../../../Assets/SampleGame/Scripts/Runtime/Common/Core/IBattlePlayerMaster.cs) を実装する。

| プロパティ | 型 | 必須条件と参照先 | [初期レコード](../../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_player_table.asset) |
| --- | --- | --- | --- |
| `Id` | `string` | 必須。テーブル内で一意。ID で取得し、行の順序には依存しない | `player_001` |
| `AssetKey` | `string` | 必須。`chr_<キャラクターID>_<バリエーション>` から Prefab を解決する | `chr_0001_00` |
| `DataKey` | `string` | 必須。`BattleCharacterActorDataRequest` がキャラクターの Data フォルダとファイル名を解決する | `0001` |

[Battle の初期化](../../battle.md) では暫定的に `SessionUseCase` の定数で ID を選び、`IMasterRepository.FindBattlePlayer` で取得する。未登録の ID、空のキー、参照先の欠落は生成前に確認する。現在の Player は一体であり、マスター ID を Actor ID にも使っている。

[表示用アセット](../../assets.md) の組み合わせを変更したら、Prefab ルートの `CharacterController`、`CharacterMovementBodyComponent`、`MotionComponent` と、ActorData の移動用 Controller および再生する Action の Clip を確認する。

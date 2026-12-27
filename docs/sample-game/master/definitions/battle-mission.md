# BattleMission マスター定義

出撃準備で選べるミッションを定義する。1レコードは、難易度に共通する1つのミッションを表す。ミッション選択の一覧・詳細・サムネイルを表示し、出撃先のステージを指定する。

[マスターデータ定義ルール](../README.md) に従う。

## 型と配置

| 対象 | 定義 |
| --- | --- |
| テーブル名 | `BattleMission` |
| テーブル型 | `SampleGame.Infrastructure.BattleMissionTableData` |
| 基底・レコード | `ScriptableTableData<string, BattleMissionTableData.Record>`。レコードは `ITableRecord<string>` と `SampleGame.Core.IBattleMissionMaster` を直接実装する |
| テーブルアセット | [`Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_mission_table.asset`](../../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_mission_table.asset) |
| テーブルの取得 | OutGame の初期化時に `IMasterRepository.LoadAsync()` が `TableDataRequest<BattleMissionTableData>` で取得する。ロード後は `BattleMissions` から `IBattleMissionMaster` の一覧を同期参照できる |
| サムネイルの取得 | OutGame の `IUIAssetRepository` が `SampleGameEngine` の [`MissionThumbnailAssetRequest`](../../../../Assets/SampleGameEngine/Scripts/Runtime/AssetRequests.cs) を使う |

テーブルと初期レコードは実装済み。ビューアは `SampleGameEngine` と `SampleGameAssets` から参照画像を扱える。ミッション一覧を開く場合は、上記のテーブルアセットも読み込む。

## スキーマ

| プロパティ | 型 | 必須 | 制約・用途 |
| --- | --- | --- | --- |
| `Id` | `string` | 必須 | テーブル内で一意の固定 ID。現在の採番例は `mission_001`。行の移動・表示名の変更・画像の差し替えで変更しない |
| `Name` | `string` | 必須 | 一覧と詳細に表示するミッション名。空白のみの値は不可 |
| `Description` | `string` | 任意 | 詳細欄に表示する作戦説明。空欄の場合は説明を省略する |
| `ThumbnailAssetKey` | `string` | 任意 | 指定時は ASCII 数字4桁。ミッション ID とは独立し、別のミッションから同じ画像を参照できる |
| `BattleStageId` | `string` | 必須 | [BattleStage.Id](battle-stage.md) を参照する |
| `StrikerBattleEnemyId` | `string` | 必須 | 突撃機の [BattleEnemy.Id](battle-enemy.md)。初期値 0001 |
| `SniperBattleEnemyId` | `string` | 必須 | 狙撃機の BattleEnemy.Id。初期値 0002 |
| `CommanderBattleEnemyId` | `string` | 必須 | 指揮機の BattleEnemy.Id。初期値 0003 |
| `InitialCount` | `int` | 必須 | 第一波の出現機数。1 以上。次の波ごとに 4 機ずつ増える |
| `SniperInterval` | `int` | 必須 | 狙撃機を混ぜる機数間隔。2 以上 |
| `ApproachHeight` | `float` | 必須 | 進入時の追加高度。0 以上。中継機に近づくと下がる |

一覧はテーブルの格納順で表示する。現在の一覧にある「01」などの番号は表示時に行順から付ける。表示順を用途ごとに変える要件が出た段階で、並び順の項目を検討する。

### 初期レコード

現在のテーブルに格納している初期レコード。

| Id | Name | ThumbnailAssetKey | BattleStageId | InitialCount | SniperInterval | ApproachHeight |
| --- | --- | --- | --- | --- | --- | --- |
| `mission_001` | 初動迎撃 | `0001` | `stage_001` | 8 | 5 | 0 |
| `mission_002` | 包囲を破れ | `0002` | `stage_002` | 12 | 5 | 4 |
| `mission_003` | 紫電の雨 | `0003` | `stage_003` | 15 | 3 | 2 |
| `mission_004` | 最後の通信 | `0004` | `stage_003` | 20 | 5 | 1 |

`0001` の解決先は `Assets/SampleGameAssets/UI/Mission/0001/Textures/tex_ui_mis_0001_thumb.png`。`0001` から `0004` まで、各ミッションの画像を登録済み。キーが空欄か画像の読み込みに失敗した場合は、Prefab の共通プレビュー（格納庫の画像）を表示する。

## 出撃準備での利用

- OutGame の `SessionUseCase` が `IMasterRepository.BattleMissions` を `SortieDomainService` に渡す。画面は有効なミッションの表示名を ViewModel から受け取り、テーブル順に表示する。取得失敗はセッションの初期化エラーとして扱い、0件の場合は選択可能な行を作らない。[ミッション選択の実装](../../out-game.md)
- 項目にフォーカスしたら、同じレコードの名前・説明・画像を右欄に表示する。サムネイル未指定・未取得時は共通プレビューを使う。画像読み込み後は同じミッションが選択中かを確認し、選択済みの別のミッションの画像を上書きしない。
- 項目を決定したら、Presenter が行のインデックスを `SortieUseCase.ConfirmMission` に渡す。UseCase が DomainService を通して対応する `Id` を解決し、出撃先を確定して難易度選択へ進む。
- テーブル作成時は `Id` の空欄・重複、`Name` の空欄、指定済み画像キーの形式と参照先を確認する。実行時は名前や ID が空の行を一覧から除き、不明な画像キーでは共通プレビューを使う。

## 出撃時のステージ解決

出撃確認で承認したら、確定したミッション ID、標準装備 ID、難易度を `SortiePlan` で BattleSession に渡す。Battle Session がミッションとステージのテーブルを読み込み、`BattleMission.BattleStageId` から `BattleStage.AssetKey` を解決して Stage Actor を生成する。同じミッションは全難易度で同じステージを使用する。初期データの `mission_003` と `mission_004` は `stage_003` を共有する。

ステージ表示中は Escape またはゲームパッドの東ボタンで出撃トップに戻り、Stage Actor とシーンを解放する。ステージのロードに失敗した場合はミッション選択を保持して難易度選択に戻る。

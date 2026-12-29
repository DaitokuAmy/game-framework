# 素材と Actor のアセット

[SampleGame の実装ルール](../../../architecture/rules/sample-game/README.md) · [マスター定義](../../rules/sample-game/dev-design-sample-game-master-data.md) · [Unity 命名規則](../../../unity/rules/dev-unity-naming-guidelines.md)

## 何をどこに置くか

| 変更したいもの | 配置先 | 例 |
| --- | --- | --- |
| 複数の場面で使える空間や部品 | [SampleGameAssets/Environment](../../../../../Assets/SampleGameAssets/Environment) | Field の地形と固有の環境演出、Prop、Sky、Mesh、Texture |
| 表示単位として組み立てた実体 | [SampleGameAssets/Actor](../../../../../Assets/SampleGameAssets/Actor) | Stage シーン、Character と Camera の Prefab、Body の構成 |
| 表示の設定 | 各 Actor 配下の Data | AnimatorController、再生する Clip とブレンド時間を参照する ActorData |
| 素材を扱う型 | [SampleGameEngine](../../../../../Assets/SampleGameEngine/Scripts/Runtime) | ActorView、ActorData の型、アドレスを組み立てる Request |
| ゲームの定義や設定 | [SampleGame/Gameplay](../../../../../Assets/SampleGame/Gameplay) | マスターテーブル、入力アセット。敵の出現条件や編成を追加する場合もゲーム側で定義する |

配置場所を決めるときは「同じ Field を別のミッションや用途で使うときにも一緒に持ち出すか」を考える。地形固有の演出は Field に含められる。バトル用の配置やライティングは Stage、どのミッションでその Stage を使うかはマスターが決める。

## 読み込んだものをいつまで持つか

同じ画像や Prefab を何度も使う場合は、ロードした素材、生成したインスタンス、読み込み結果を待つ操作の寿命を個別に決める。Storage の選択は [AssetSystem](../game-framework/dev-design-game-framework-asset-system.md)、画像キャッシュと表示の更新は [クラス実例](examples/dev-design-sample-game-mission-selection.md) を参照する。

| 用途 | 所有者と選択 | 終了・切り替え時の扱い |
| --- | --- | --- |
| ミッションのサムネイル | [UIAssetRepository](../../../../../Assets/SampleGame/Scripts/Runtime/OutGame/Infrastructure/Repository/UIAssetRepository.cs) が `LruAssetStorage` で最大 8 件を保持 | 候補が変わったら UseCase が古い結果の反映を止める。キャッシュはセッション終了時に解放する |
| キャラクターの Prefab と ActorData | Battle の ActorAssetRepository が `SimpleAssetStorage` で保持 | Player の削除時は Coordinator が生成した実体を解放する。素材はセッション内で再利用できる |
| 加算ロードした Stage シーン | 同じ Repository が `SimpleSceneStorage` で保持 | Stage の削除時に明示的にアンロードする。ロード中に解除要求があれば完了後に解放する |

## Field から Stage を組む

[Field 004](../../../../../Assets/SampleGameAssets/Environment/Field/004/Prefabs/pfb_env_fld_004.prefab) を使う [Stage 0001](../../../../../Assets/SampleGameAssets/Actor/Stage/0001/Scenes/scn_act_stg_0001_battle.unity) の例。パスは `Assets/SampleGameAssets/` からの相対位置。

```text
Environment/Field/004/Prefabs/pfb_env_fld_004.prefab
Actor/Stage/0001/
├── Scenes/scn_act_stg_0001_battle.unity
└── Data/dat_act_stg_0001_battle.asset
```

1. Field を Prefab にまとめる。Stage シーンに `Root` を作り、シーンルートのうち一つだけに `ActorBodyRoot` を付ける。`Root` の下に Field の Prefab、スポーン用の Locator、ライトや環境設定を配置する。ベイクしたデータも Stage 側で管理する。
2. [BattleStage](master-data/dev-design-sample-game-master-data-battle-stage.md) の `AssetKey` から `BattleStageSceneRequest` がシーンのパスを作る。Field への参照はシーンに保存される。`004` と `0001` は独立したキーで、桁を変換して Field を検索する処理は不要。
3. [ActorAssetRepository](../../../../../Assets/SampleGame/Scripts/Runtime/Battle/Infrastructure/Repository/ActorAssetRepository.cs) が加算ロードし、`FindBodyRoot` でマーカーの付いたルートを特定する。対象がゼロまたは複数ならロードに失敗する。`LoadStageBodyRootAsync` が返す GameObject を Coordinator が ActorBody にする。
4. `player_spawn` のワールド座標と向きが Stage の ViewPort から取れることを確認する。防衛戦では [中継機と進入口](dev-design-sample-game-signal-break.md#ステージの編集) も同じ経路で取得する。Actor 削除時はアクティブシーンを復元し、Actor と Body を解放して、ロードした要求に対応するシーンを Repository からアンロードする。

[BattleStageActorData](../../../../../Assets/SampleGameEngine/Scripts/Runtime/Actor/Data/BattleStageActorData.cs) は現在空で、Stage の `DataKey` は予約列。Stage 生成はシーンのキーで完結する。表示固有の設定を追加するときに用途を決める。

## マスターから表示を解決する

| 入力の例 | 解決先 |
| --- | --- |
| `BattleMission.BattleStageId` → `stage_001` | [Stage テーブル](../../../../../Assets/SampleGame/Gameplay/Table/dat_gameplay_battle_stage_table.gftable) の `AssetKey` → `0001` |
| `BattlePlayer.AssetKey` → `chr_0001_00` | [Character の Prefab](../../../../../Assets/SampleGameAssets/Actor/Character/0001/Prefabs/pfb_act_chr_0001_00.prefab) |
| `BattlePlayer.DataKey` → `0001` | [BattleCharacterActorData](../../../../../Assets/SampleGameAssets/Actor/Character/0001/Data/dat_act_chr_0001_battle.asset) |
| Camera の `battle` | [Camera の Prefab](../../../../../Assets/SampleGameAssets/Actor/Camera/battle/Prefabs/pfb_act_cam_battle.prefab) |

マスター ID はゲーム上の定義を選ぶ。`AssetKey` と `DataKey` はそれぞれ実体と設定を選ぶ。実行中に同じマスターから複数体を出すなら、それぞれを区別できる Actor ID を割り当てる。

パスの規則は [Prefab とシーンの Request](../../../../../Assets/SampleGameEngine/Scripts/Runtime/AssetRequests.cs) や [キャラクターデータの Request](../../../../../Assets/SampleGameEngine/Scripts/Runtime/Actor/Data/BattleCharacterActorDataRequest.cs) に置く。Repository は読み込みと Storage の寿命を担当する。Coordinator は取得した素材から実体を組み立てる。ゲームのテーブルを参照せずに素材だけでも表示できるようにする。

素材を移すときは `.meta` を一緒に移して GUID を維持する。文字列で解決する Request のアドレス、ロード設定、Prefab・シーンの参照をそれぞれ確認する。

## 防衛戦の機体・武器と環境素材

- [Actor/Enemy/0001](../../../../../Assets/SampleGameAssets/Actor/Enemy/0001) と [Actor/Weapon/0001](../../../../../Assets/SampleGameAssets/Actor/Weapon/0001) では、ID ごとに Prefabs、Meshes、Materials、Textures を分ける。マスターの AssetKey から EnemyPrefabAssetRequest と WeaponPrefabAssetRequest がパスを組み立てる。機種ごとの上書きは [BattleEnemy](master-data/dev-design-sample-game-master-data-battle-enemy.md) を参照する。
- [Actor/Relay/0001](../../../../../Assets/SampleGameAssets/Actor/Relay/0001) に通信中継機の Prefab、Mesh、Material を置く。Battle シーンの ServiceInstaller が Prefab を参照し、RelayActorCoordinator が ID `0001` で生成する。

- [Actor/Weapon/0001/Data](../../../../../Assets/SampleGameAssets/Actor/Weapon/0001/Data) に DataKey で読み込む武器の ActorData と、そこから直接参照する発射シーケンスを置く。
- [ParticleSystem](../../../../../Assets/SampleGameAssets/ParticleSystem) のワールド用演出は `World/<用途>/<用途><3桁ID>/Prefabs/pfb_ps_wld_<用途><3桁ID>.prefab` に置く。UnityAIParticleSystem の JSON とコンパイル済みアセットは同じ ID フォルダの `Data` に置く。ループ用の Prefab は末尾に `_lp` を付ける。ワールド用マテリアルは、それを使う用途フォルダか ID フォルダの `Materials` に置く。ID フォルダ内のマテリアル名には演出 ID を含める。たとえば `mat_ps_wld_pulse001_ring` とする。用途をまたいで共有する場合は `World/Materials` に置いてよい。テクスチャは共用素材として `ParticleSystem/Textures` に置く。名前は `tex_ps_<素材の種類><3桁ID>` とし、使用する演出の名前や ID は含めない。たとえば `tex_ps_fireball001` や `tex_ps_smoke002` とする。ワールド用のマテリアル名は `mat_ps_wld_` で始める。ParticleSystem 用メッシュは `ParticleSystem/Meshes` に置く。外部素材を調整するときは依存先も複製し、元の配布フォルダに参照を残さない。
- [Projectile/Bullet/tracer/tracer001](../../../../../Assets/SampleGameAssets/Projectile/Bullet/tracer/tracer001) には、弾の Prefab を `Prefabs`、専用マテリアルを `Materials` に置く。飛翔体は武器本体と独立して管理する。
- [Environment/Prop/001](../../../../../Assets/SampleGameAssets/Environment/Prop/001) に建物・車両・岩などの共通部品、[Environment/Sky](../../../../../Assets/SampleGameAssets/Environment/Sky) に遠景を置く。Field の Prefab は共通部品を配置し、Stage のシーンで使用する。ゲーム固有の Shader は [SampleGameEngine/Shaders](../../../../../Assets/SampleGameEngine/Shaders) に置く。
